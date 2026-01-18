using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32; // Do okienka wyboru plików
using System.Windows.Media.Imaging; // Do wyświetlania obrazków
using NAudio.Wave; // To nasza nowa biblioteka

namespace EnigmaMesh
{
    public partial class MainWindow : Window
    {
        // Zmienne do Audio
        private WaveInEvent? _waveIn;       // Nagrywarka
        private MemoryStream? _audioBuffer; // Bufor w pamięci (tu trzymamy nagranie)
        private TcpListener? _server;      
        private TcpClient? _client;        
        private StreamReader? _reader;     
        private StreamWriter? _writer;     
        
        private Crypto _myCrypto;          // Nasz silnik szyfrujący
        private string? _partnerPublicKey; // Klucz publiczny kolegi (otrzymany przez sieć)
        private bool _isConnected = false;

        public MainWindow()
        {
            InitializeComponent();
            
            // 1. Generujemy nasze klucze przy starcie
            _myCrypto = new Crypto();
            Log("🔐 Wygenerowano parę kluczy RSA-2048.");
            Log("Skonfiguruj porty i połącz się.");
        }

        private async void BtnStartServer_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int port = int.Parse(TxtMyPort.Text);
                _server = new TcpListener(IPAddress.Any, port);
                _server.Start();

                BtnStartServer.IsEnabled = false; 
                Log($"⏳ SERWER START na porcie {port}...");

                _client = await _server.AcceptTcpClientAsync();
                Log("✅ KTOŚ SIĘ POŁĄCZYŁ!");
                
                SetupStreams();
            }
            catch (Exception ex)
            {
                Log($"BŁĄD: {ex.Message}");
                BtnStartServer.IsEnabled = true;
            }
        }

        private async void BtnConnect_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string ip = TxtTargetIP.Text;
                int port = int.Parse(TxtTargetPort.Text);
                Log($"📞 Łączenie z {ip}:{port}...");

                _client = new TcpClient();
                await _client.ConnectAsync(ip, port);
                Log("✅ POŁĄCZONO!");
                
                SetupStreams();
            }
            catch (Exception ex)
            {
                Log($"BŁĄD POŁĄCZENIA: {ex.Message}");
            }
        }

        private async void SetupStreams()
        {
            if (_client == null) return;
            _isConnected = true;
            BtnConnect.IsEnabled = false;

            var stream = _client.GetStream();
            _reader = new StreamReader(stream);
            _writer = new StreamWriter(stream) { AutoFlush = true };

            // 2. HANDSHAKE: Natychmiast wyślij swój klucz publiczny
            await _writer.WriteLineAsync($"KEY|{_myCrypto.PublicKey}");
            Log("📤 Wysłano klucz publiczny do partnera.");

            // Uruchom nasłuch
            Task.Run(() => ReceiveLoop());
        }

        private async Task ReceiveLoop()
        {
            try
            {
                while (_isConnected && _reader != null)
                {
                    string? rawMessage = await _reader.ReadLineAsync();
                    if (rawMessage == null) break; 

                    Dispatcher.Invoke(() => HandleIncomingMessage(rawMessage));
                }
            }
            catch
            {
                Dispatcher.Invoke(() => Log("⚠️ Rozłączono."));
            }
        }

        // --- 3. MÓZG OPERACJI: ODBIERANIE DANYCH ---
       private void HandleIncomingMessage(string raw)
        {
            if (raw.StartsWith("KEY|"))
            {
                _partnerPublicKey = raw.Substring(4);
                Log("📥 Otrzymano klucz publiczny. Tryb Hybrydowy GOTOWY.");
            }
            else if (raw.StartsWith("HYB|"))
            {
                try
                {
                    // Rozbijamy paczkę na części
                    string[] parts = raw.Split('|');
                    // parts[0] = "HYB"
                    // parts[1] = EncryptedKey
                    // parts[2] = EncryptedIV
                    // parts[3] = EncryptedContent
                    // parts[4] = Type (TXT/IMG)

                    if (parts.Length < 5) return;

                    // 1. Odszyfruj klucze AES za pomocą naszego RSA
                    byte[] aesKey = _myCrypto.DecryptRSA(Convert.FromBase64String(parts[1]));
                    byte[] aesIV  = _myCrypto.DecryptRSA(Convert.FromBase64String(parts[2]));

                    // 2. Odszyfruj treść za pomocą odzyskanego AES
                    byte[] cipherBytes = Convert.FromBase64String(parts[3]);
                    string decryptedText = Crypto.DecryptAes(cipherBytes, aesKey, aesIV);
                    string type = parts[4];

                    if (type == "TXT")
                    {
                        AddMessage("ON", decryptedText);
                    }
                    else if (type == "IMG")
                    {
                        // Wyświetl obrazek!
                        AddMessage("ON", "[Wysłał Zdjęcie]");
                        ShowImagePopup(decryptedText);
                    }
                    // ... (kod z poprzednich etapów: TXT i IMG) ...
                    
                    else if (type == "IMG")
                    {
                        AddMessage("ON", "[Wysłał Zdjęcie]");
                        ShowImagePopup(decryptedText);
                    }
                    // --- NOWOŚĆ: Odtwarzanie dźwięku ---
                    else if (type == "VOC")
                    {
                        AddMessage("ON", "[🎤 Notatka Głosowa - Odtwarzanie...]");
                        PlayAudio(decryptedText);
                    }
                }
                catch (Exception ex)
                {
                    Log($"Błąd deszyfrowania: {ex.Message}");
                }
                
            }
        }

        // Pomocnicza metoda do wyświetlania obrazka w nowym oknie
        private void ShowImagePopup(string base64)
        {
            try 
            {
                byte[] imageBytes = Convert.FromBase64String(base64);
                
                Window imgWindow = new Window();
                imgWindow.Title = "Podgląd Obrazu (Prawy Przycisk = Skanuj)";
                imgWindow.Width = 600;
                imgWindow.Height = 500;
                imgWindow.Background = System.Windows.Media.Brushes.Black;

                System.Windows.Controls.Image img = new System.Windows.Controls.Image();
                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.StreamSource = new MemoryStream(imageBytes);
                bitmap.EndInit();
                img.Source = bitmap;

                // --- MENU KONTEKSTOWE (Prawy Przycisk) ---
                ContextMenu menu = new ContextMenu();
                MenuItem scanItem = new MenuItem() { Header = "🕵️‍♂️ Skanuj (Szukaj ukrytego tekstu)" };
                
                // Co się stanie jak klikniesz "Skanuj"
                scanItem.Click += (s, e) => 
                {
                    try
                    {
                        string secret = Stego.ExtractText(imageBytes);
                        MessageBox.Show($"Znaleziono sekret:\n\n{secret}", "Raport GhostWriter");
                    }
                    catch { MessageBox.Show("Nic nie znaleziono lub obraz uszkodzony."); }
                };
                
                menu.Items.Add(scanItem);
                img.ContextMenu = menu;
                // -------------------------------------------

                imgWindow.Content = img;
                imgWindow.Show();
            }
            catch { Log("Błąd wyświetlania obrazka."); }
        }

        // --- 4. WYSYŁANIE (SZYFROWANIE) ---
        // --- NOWOŚĆ: Wybór pliku ---
        private void BtnFile_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Obrazki|*.png;*.jpg;*.bmp"; // PNG jest najlepsze do steganografii
            
            if (openFileDialog.ShowDialog() == true)
            {
                byte[] imageBytes = File.ReadAllBytes(openFileDialog.FileName);
                string base64Image;
                string logMsg = "Wysłano Obrazek";

                // --- STEGANOGRAFIA ---
                if (ChkStego.IsChecked == true && !string.IsNullOrWhiteSpace(TxtMessage.Text))
                {
                    // 1. Ukrywamy tekst w obrazku
                    string secret = TxtMessage.Text;
                    base64Image = Stego.EmbedText(imageBytes, secret);
                    
                    logMsg = "Wysłano GHOST IMAGE 👻 (z ukrytym tekstem)";
                    TxtMessage.Clear(); // Czyścimy tekst, bo poszedł w piksele
                    ChkStego.IsChecked = false; // Reset
                }
                else
                {
                    // Zwykły obrazek
                    base64Image = Convert.ToBase64String(imageBytes);
                }
                
                // Wyślij (używając istniejącego szyfrowania AES+RSA)
                SendHybridData(base64Image, "IMG");
                
                Log($"📤 {logMsg}");
                ChatList.Items.Add($"JA: [{logMsg}]");
                if (ChatList.Items.Count > 0) ChatList.ScrollIntoView(ChatList.Items[ChatList.Items.Count - 1]);
            }
        }

        // --- ZMODYFIKOWANA METODA: SendMessage ---
        private void SendMessage()
        {
            string msg = TxtMessage.Text;
            if (string.IsNullOrWhiteSpace(msg)) return;

            // Pokaż u siebie
            ChatList.Items.Add($"JA: {msg}");
            ChatList.ScrollIntoView(ChatList.Items[ChatList.Items.Count - 1]);
            TxtMessage.Clear();

            // Wyślij jako tekst
            SendHybridData(msg, "TXT");
        }

        // --- GŁÓWNA METODA SZYFRUJĄCA (HYBRYDOWA) ---
        private async void SendHybridData(string content, string type)
        {
            if (_isConnected && _writer != null && _partnerPublicKey != null)
            {
                try 
                {
                    // 1. Generuj jednorazowy klucz AES
                    var aes = Crypto.GenerateAesKeys();

                    // 2. Zaszyfruj treść przy użyciu AES (szybko i bez limitu)
                    byte[] encryptedContent = Crypto.EncryptAes(content, aes.Key, aes.IV);

                    // 3. Zaszyfruj klucze AES przy użyciu RSA partnera (bezpiecznie)
                    byte[] encryptedKey = Crypto.EncryptRSA(aes.Key, _partnerPublicKey);
                    byte[] encryptedIV  = Crypto.EncryptRSA(aes.IV, _partnerPublicKey);

                    // 4. Konwersja na Base64 do wysyłki
                    string strKey = Convert.ToBase64String(encryptedKey);
                    string strIV  = Convert.ToBase64String(encryptedIV);
                    string strContent = Convert.ToBase64String(encryptedContent);

                    // 5. Wyślij paczkę: HYB|Key|IV|Content|Type
                    await _writer.WriteLineAsync($"HYB|{strKey}|{strIV}|{strContent}|{type}");
                }
                catch (Exception ex)
                {
                    Log($"Błąd szyfrowania: {ex.Message}");
                }
            }
            else
            {
                Log("⚠️ Brak połączenia lub klucza partnera.");
            }
        }

        private void AddMessage(string sender, string msg)
        {
            ChatList.Items.Add($"{sender}: {msg}");
            if (ChatList.Items.Count > 0)
                ChatList.ScrollIntoView(ChatList.Items[ChatList.Items.Count - 1]);
        }

        private void BtnSend_Click(object sender, RoutedEventArgs e) => SendMessage();
        private void TxtMessage_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) SendMessage(); }

        private void PlayAudio(string base64)
        {
            Task.Run(() => 
            {
                try
                {
                    byte[] audioBytes = Convert.FromBase64String(base64);
                    
                    using (var ms = new MemoryStream(audioBytes))
                    using (var rdr = new RawSourceWaveStream(ms, new WaveFormat(44100, 1)))
                    using (var waveOut = new WaveOutEvent())
                    {
                        waveOut.Init(rdr);
                        waveOut.Play();
                        
                        // Czekaj aż skończy grać
                        while (waveOut.PlaybackState == PlaybackState.Playing)
                        {
                            System.Threading.Thread.Sleep(100);
                        }
                    }
                }
                catch { /* Ignoruj błędy odtwarzania */ }
            });
        }
        private void Log(string message)
        {
            TxtLogs.Text += $"\n[{DateTime.Now:HH:mm:ss}] {message}";
            LogScroller.ScrollToBottom();
        }
        // --- OBSŁUGA MIKROFONU (Walkie-Talkie) ---

        // 1. Wciśnięcie przycisku -> START NAGRYWANIA
        private void BtnMic_Down(object sender, MouseButtonEventArgs e)
        {
            try
            {
                BtnMic.Background = System.Windows.Media.Brushes.Red; // Sygnalizacja nagrywania
                
                _audioBuffer = new MemoryStream();
                _waveIn = new WaveInEvent();
                _waveIn.WaveFormat = new WaveFormat(44100, 1); // Jakość CD, Mono

                // Gdy mikrofon ma dane, zapisz je do bufora
                _waveIn.DataAvailable += (s, a) =>
                {
                    _audioBuffer.Write(a.Buffer, 0, a.BytesRecorded);
                };

                _waveIn.StartRecording();
            }
            catch (Exception ex)
            {
                Log($"Błąd mikrofonu: {ex.Message}");
            }
        }

        // 2. Puszczenie przycisku -> STOP i WYSYŁKA
        private void BtnMic_Up(object sender, MouseButtonEventArgs e)
        {
            try
            {
                BtnMic.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(51, 51, 51)); // Przywróć kolor

                if (_waveIn == null) return;

                _waveIn.StopRecording();
                _waveIn.Dispose(); // Zwolnij mikrofon
                _waveIn = null;

                if (_audioBuffer != null && _audioBuffer.Length > 0)
                {
                    // Zamień nagranie na Base64
                    byte[] audioBytes = _audioBuffer.ToArray();
                    string base64Audio = Convert.ToBase64String(audioBytes);

                    // Wyślij zaszyfrowane jako typ "VOC" (Voice)
                    SendHybridData(base64Audio, "VOC");
                    
                    Log($"📤 Wysłano notatkę głosową ({audioBytes.Length / 1024} KB)");
                    ChatList.Items.Add("JA: [🎤 Notatka Głosowa]");
                    if (ChatList.Items.Count > 0) ChatList.ScrollIntoView(ChatList.Items[ChatList.Items.Count - 1]);
                }
            }
            catch (Exception ex)
            {
                Log($"Błąd wysyłania audio: {ex.Message}");
            }
        }
        
        
    }
    
}