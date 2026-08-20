✨ Key Features실시간 객체 검출 및 영상 스트리밍: OpenCV 웹캠 스트림에 YOLO 모델 추론을 실시간 적용하여 바운딩 박스가 오버레이된 영상을 지속 스트리밍합니다[cite: 2].고속 TCP/IP 바이너리 통신 프로토콜: 이미지 및 로그 데이터 앞에 4바이트 길이 헤더를 패킹하여 패킷 뭉침/깨짐 없이 안정적으로 수신합니다.  UI 프리징 방지 (비동기 멀티스레딩): 네트워크 I/O 수신 루프를 백그라운드 워커 스레드(Task.Run)로 분리하여 스트리밍 중에도 UI 컨트롤(연결/해제 등)이 즉각 반응합니다.  크로스 스레드 메모리 누수 방지: 수신된 이미지 바이트를 BitmapImage로 변환 후 Freeze()를 적용하여 가비지 컬렉터 부담과 메모리 누수를 방지합니다[cite: 3].상태 비교 기반 로그 버퍼 과부하 방지: 매 프레임 발생하는 불필요한 로그 출력을 차단하기 위해, 직전 감지 상태(_lastLogText)와 달라진 시점에만 타임스탬프 로그를 출력합니다.  🛠️ Tech Stack구분기술 스택설명Client (GUI)C# (.NET WPF), XAML데스크톱 모니터링 UI 및 스트림 렌더링[cite: 3]AI BackendPython 3.11, Ultralytics YOLO실시간 객체 검출 추론 엔진[cite: 2]Vision / MediaOpenCV (cv2)웹캠 프레임 캡처 및 이미지 바이너리 인코딩[cite: 2]CommunicationTCP/IP Socket, struct이기종 언어 간 고속 바이너리 통신  🚀 Getting Started1. Python Server SetupBash# 가상환경 생성 및 활성화
python -m venv venv
source venv/bin/activate  # Windows: venv\Scripts\activate

# 필수 라이브러리 설치
pip install ultralytics opencv-python

# 서버 실행 (Port 9999 대기)
python yolo_server.py
2. C# WPF Client SetupVisual Studio에서 Wpf_YOLO1.sln 솔루션 파일을 엽니다[cite: 3].빌드 타겟을 x64 또는 Any CPU로 설정하고 실행(F5)합니다.UI 화면에서 [영상 연결] 버튼을 클릭하여 파이썬 서버와 통신을 시작합니다[cite: 3].💡 Troubleshooting & Engineering Highlights패킷 단편화(Fragmentation) 극복 (ReadExactBytesAsync)TCP 스트림의 경계 없는 특성으로 인해 대용량 이미지가 쪼개져 들어오는 문제를 해결하기 위해, 지정한 바이트 수만큼 루프를 돌며 안전하게 채워 읽는 스트림 수신 엔진을 구현했습니다[cite: 3].이기종 간 엔디안(Endian) 불일치 해결Python 서버의 Big-Endian 전송 데이터(!I)를 Windows x86/x64 환경의 Little-Endian에 맞춰 Array.Reverse()로 바이트를 뒤집어 정확한 데이터 크기를 복원했습니다.  로그 폭탄(Log Bomb) 방지Python 단에서 감지 라벨을 정렬(sort())하고 C# 단에서 캐시 변수(_lastLogText) 비교 로직을 적용하여 UI 텍스트 렌더링 부하를 대폭 감축했습니다[cite: 2, 3].
