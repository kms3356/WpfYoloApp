import socket
import cv2
import struct
from ultralytics import YOLO

def start_server():
    # 1. YOLO 모델 및 소켓 서버 초기화
    model = YOLO("yolo26n.pt")
    server = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    server.bind(('127.0.0.1', 9999)) # 로컬 호스트, 포트 9999
    server.listen(1)
    print("YOLO 소켓 서버가 9999 포트에서 대기 중")

    try:
        while True:
            conn, addr = server.accept()
            print(f"C# 클라이언트 연결됨: {addr}")
            cap = cv2.VideoCapture(0) # 웹캠 오픈

            while cap.isOpened():
                ret, frame = cap.read()
                if not ret:
                    break

                # YOLO 객체 인식 수행
                results = model.predict(frame, verbose=False)
                annotated_frame = results[0].plot() 

                # 퍼센트를 빼고 물체 이름만 리스트에.
                detected_objects = []
                for box in results[0].boxes:
                    cls_id = int(box.cls[0])
                    label = model.names[cls_id]
                    detected_objects.append(label)
                
                # 로그 중복 폭탄 터지는 것 막기.
                detected_objects.sort() 
                log_str = ", ".join(detected_objects) if detected_objects else "No objects"

                # 이미지 및 로그 바이너리 변환
                _, buffer = cv2.imencode('.jpg', annotated_frame)
                img_bytes = buffer.tobytes()
                log_bytes = log_str.encode('utf-8')

                try:
                    conn.sendall(struct.pack('!I', len(log_bytes)) + log_bytes)
                    conn.sendall(struct.pack('!I', len(img_bytes)) + img_bytes)
                except socket.error:
                    print("클라이언트와 연결이 끊어짐.")
                    break

            cap.release()
            conn.close()
    except KeyboardInterrupt:
        print("\n서버 종료.")
    finally:
        server.close()

if __name__ == "__main__":
    start_server()