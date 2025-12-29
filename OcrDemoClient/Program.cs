using System;
using System.Threading.Tasks;
using SocketIOClient;
using System.IO;

namespace ConsoleApp1
{
    class Program
    {
        static async Task Main(string[] args)
        {
            var serverUrl = "http://localhost:5000";

            var socket = new SocketIOClient.SocketIO(serverUrl, new SocketIOOptions
            {
                Reconnection = true,
                ReconnectionAttempts = 5,
                ConnectionTimeout = TimeSpan.FromSeconds(10),
                Transport = SocketIOClient.Transport.TransportProtocol.WebSocket
            });

            // 연결 성공 이벤트
            socket.OnConnected += (sender, e) =>
            {
                Console.WriteLine("Socket.IO: Connected to " + serverUrl);
            };

            // 연결 해제 이벤트
            socket.OnDisconnected += (sender, e) =>
            {
                Console.WriteLine("Socket.IO: Disconnected - Reason: " + e);
            };

            // 연결 오류 이벤트 추가
            socket.OnError += (sender, e) =>
            {
                Console.WriteLine("Socket.IO Error: " + e);
            };

            // 서버 메시지 수신
            socket.On("serverMessage", response =>
            {
                try
                {
                    var msg = response.GetValue<string>();
                    Console.WriteLine("Received [serverMessage]: " + msg);
                }
                catch
                {
                    Console.WriteLine("Received [serverMessage] (non-string payload): " + response);
                }
            });

            // 모든 이벤트 로깅
            socket.OnAny((eventName, response) =>
            {
                Console.WriteLine($"Event '{eventName}' received: {response}");
            });

            Console.WriteLine("서버에 연결 중...");

            try
            {
                await socket.ConnectAsync();
                Console.WriteLine("연결 성공!");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Failed to connect: " + ex.Message);
                Console.WriteLine("상세 정보: " + ex.ToString());
                return;
            }

            Console.WriteLine("명령: (s) 전송, (q) 종료");

            // 사용자 입력 루프
            while (true)
            {
                var keyInfo = Console.ReadKey(intercept: true);

                if (keyInfo.Key == ConsoleKey.Q)
                {
                    Console.WriteLine("\n종료 중...");
                    break;
                }
                string filePath = @"C:\src\test.mp4";
                if (!File.Exists(filePath))
                {
                    throw new FileNotFoundException("The specified file was not found.", filePath);
                }

                try
                {
                    // Read the entire file content into a byte array
                    byte[] videoBytes = File.ReadAllBytes(filePath);

                    string base64Video = Convert.ToBase64String(videoBytes);
                    string dataUrl = $"data:video/mp4;base64,{base64Video}";

                    var payload = new { video = dataUrl };
                    await socket.EmitAsync("upload_video", payload);

                    Console.WriteLine("\n비디오 파일이 Base64로 인코딩되어 서버로 전송되었습니다.");

                    socket.On("frame", response =>
                    {
                        try
                        {
                            var msg = response.GetValue<string>();
                            Console.WriteLine("Received [serverMessage]: " + msg);
                        }
                        catch
                        {
                            Console.WriteLine("Received [serverMessage] (non-string payload): " + response);
                        }
                    });
                }
                catch (OutOfMemoryException ex)
                {
                    // Handle cases where the video file is too large for memory
                    Console.WriteLine($"Error: File too large to convert to Base64 in memory. {ex.Message}");
                    throw;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"An error occurred: {ex.Message}");
                    throw;
                }
            }

            try
            {
                await socket.DisconnectAsync();
                Console.WriteLine("연결 종료 완료");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Disconnect failed: " + ex.Message);
            }
        }
    }
}