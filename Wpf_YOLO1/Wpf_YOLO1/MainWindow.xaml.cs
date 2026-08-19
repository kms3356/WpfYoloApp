using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Wpf_YOLO1
{
    using System;
    using System.IO;
    using System.Net.Sockets;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Windows;
    using System.Windows.Media.Imaging;
    public partial class MainWindow : Window
    {
        private TcpClient _client;
        private NetworkStream _stream;
        private CancellationTokenSource _cts;
        private bool _isConnected = false;
        private string _lastLogText = string.Empty;
        public MainWindow()
        {
            InitializeComponent();
        }

        // [영상 연결] 버튼 클릭
        private async void BtnConnect_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _client = new TcpClient();
                // 파이썬 서버에 비동기 연결 시도
                await _client.ConnectAsync("127.0.0.1", 9999);
                _stream = _client.GetStream();

                _cts = new CancellationTokenSource();
                _isConnected = true;

                BtnConnect.IsEnabled = false;
                BtnDisconnect.IsEnabled = true;
                AppendLog("파이썬 YOLO 서버에 성공적으로 연결.");

                // 데이터 수신 루프를 백그라운드 태스크로 분리하여 실행 (UI 프리징 방지)
                _ = Task.Run(() => ReceiveStreamAsync(_cts.Token));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"연결 실패: {ex.Message}\n파이썬 서버 먼저 확인.", "오류", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // [연결 해제] 버튼 클릭
        private void BtnDisconnect_Click(object sender, RoutedEventArgs e)
        {
            Disconnect();
        }

        // [종료] 버튼 클릭
        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            Disconnect();
            Application.Current.Shutdown();
        }

        // 실시간 데이터 수신 핵심 루프
        private async Task ReceiveStreamAsync(CancellationToken token)
        {
            try
            {
                while (_isConnected && !token.IsCancellationRequested)
                {
                    // 1. 로그 데이터 길이 읽기 (4바이트)
                    byte[] logLenBytes = await ReadExactBytesAsync(_stream, 4, token);
                    if (BitConverter.IsLittleEndian) Array.Reverse(logLenBytes); // 엔디안 변환
                    int logLen = BitConverter.ToInt32(logLenBytes, 0);

                    // 2. 로그 데이터 문자열 읽기
                    byte[] logBytes = await ReadExactBytesAsync(_stream, logLen, token);
                    string logText = Encoding.UTF8.GetString(logBytes);

                    // 3. 이미지 데이터 길이 읽기 (4바이트)
                    byte[] imgLenBytes = await ReadExactBytesAsync(_stream, 4, token);
                    if (BitConverter.IsLittleEndian) Array.Reverse(imgLenBytes);
                    int imgLen = BitConverter.ToInt32(imgLenBytes, 0);

                    // 4. 이미지 바이너리 데이터 읽기
                    byte[] imgBytes = await ReadExactBytesAsync(_stream, imgLen, token);

                    // 5. UI 스레드로 토스하여 화면 갱신
                    Dispatcher.Invoke(() =>
                    {
                        UpdateUI(imgBytes, logText);
                    });
                }
            }
            catch (Exception ex)
            {
                if (_isConnected)
                {
                    Dispatcher.Invoke(() =>
                    {
                        AppendLog($"연결 실패: {ex.Message}");
                        Disconnect();
                    });
                }
            }
        }

        // 지정한 바이트 수만큼 스트림에서 정확히 유실 없이 읽어오는 헬퍼 메서드
        private async Task<byte[]> ReadExactBytesAsync(NetworkStream stream, int count, CancellationToken token)
        {
            byte[] buffer = new byte[count];
            int offset = 0;
            while (offset < count)
            {
                int read = await stream.ReadAsync(buffer, offset, count - offset, token);
                if (read == 0) throw new Exception("서버 연결 종료.");
                offset += read;
            }
            return buffer;
        }

        // 화면 갱신 수행
        private void UpdateUI(byte[] imgBytes, string logText)
        {
            try
            {
                // 바이트 배열을 Writeable/BitmapImage로 변환
                BitmapImage bitmap = new BitmapImage();
                using (MemoryStream ms = new MemoryStream(imgBytes))
                {
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.StreamSource = ms;
                    bitmap.EndInit();
                }
                bitmap.Freeze(); // 크로스 스레드 환경에서 메모리 릭 방지를 위해 필수 고정
                WebcamViewer.Source = bitmap;
            }
            catch { /* 프레임 손상 시 무시 */ }

            // 로그 출력
            if (!string.IsNullOrEmpty(logText) && logText != "No objects")
            {
                // 1. 직전 로그와 내용이 다를 때만(새로운 객체 등장/조합 변경) 로그 출력
                if (logText != _lastLogText)
                {
                    AppendLog($"[{DateTime.Now:HH:mm:ss}] 감지됨: {logText}");
                    _lastLogText = logText; // 최신 상태 업데이트
                }
            }
            else if (logText == "No objects")
            {
                // 2. 화면에 아무것도 안 잡히면 직전 로그를 초기화해서 
                // 같은 물체가 나중에 다시 들어왔을 때 새로 찍히도록 처리
                _lastLogText = string.Empty;
            }
        }

        private void Disconnect()
        {
            if (!_isConnected) return;

            _isConnected = false;
            _cts?.Cancel();
            _stream?.Close();
            _client?.Close();

            BtnConnect.IsEnabled = true;
            BtnDisconnect.IsEnabled = false;
            WebcamViewer.Source = null;
            AppendLog("연결이 해제되었습니다.");
        }

        private void AppendLog(string text)
        {
            TxtLog.AppendText(text + "\n");
            TxtLog.ScrollToEnd(); // 스크롤을 항상 아래로 고정
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            Disconnect();
            base.OnClosing(e);
        }
    }
}