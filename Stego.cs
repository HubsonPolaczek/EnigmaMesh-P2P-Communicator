using System;
using System.Text;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace EnigmaMesh
{
    public static class Stego
    {
        // 1. UKRYWANIE (Embed)
        public static string EmbedText(byte[] imageBytes, string secretText)
        {
            // Ładujemy obrazek z bajtów
            using (Image<Rgba32> image = Image.Load<Rgba32>(imageBytes))
            {
                // Zamieniamy tajny tekst na bity + dodajemy znak stopu (null terminator)
                byte[] textBytes = Encoding.UTF8.GetBytes(secretText + "\0"); 
                
                int byteIndex = 0;
                int bitIndex = 0;

                // Lecimy po pikselach
                for (int y = 0; y < image.Height; y++)
                {
                    for (int x = 0; x < image.Width; x++)
                    {
                        if (byteIndex >= textBytes.Length) goto Finished; // Koniec tekstu

                        Rgba32 pixel = image[x, y];

                        // Bierzemy aktualny bajt do ukrycia
                        byte currentByte = textBytes[byteIndex];
                        
                        // Bierzemy konkretny bit (0 lub 1) z tego bajtu
                        int bit = (currentByte >> (7 - bitIndex)) & 1;

                        // Modyfikujemy składową BLUE (niebieski) piksela
                        // Jeśli bit=1 -> ustawiamy ostatni bit koloru na 1
                        // Jeśli bit=0 -> ustawiamy ostatni bit koloru na 0
                        if (bit == 1)
                            pixel.B = (byte)(pixel.B | 1);
                        else
                            pixel.B = (byte)(pixel.B & ~1);

                        // Zapisujemy zmieniony piksel
                        image[x, y] = pixel;

                        bitIndex++;
                        if (bitIndex == 8) // Zapisaliśmy cały bajt (8 bitów)
                        {
                            bitIndex = 0;
                            byteIndex++;
                        }
                    }
                }

                Finished:
                // Zwracamy zmieniony obrazek jako Base64
                using (var ms = new System.IO.MemoryStream())
                {
                    image.SaveAsPng(ms);
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        // 2. ODCZYTYWANIE (Extract)
        public static string ExtractText(byte[] imageBytes)
        {
            using (Image<Rgba32> image = Image.Load<Rgba32>(imageBytes))
            {
                var byteList = new System.Collections.Generic.List<byte>();
                byte currentByte = 0;
                int bitIndex = 0;

                for (int y = 0; y < image.Height; y++)
                {
                    for (int x = 0; x < image.Width; x++)
                    {
                        Rgba32 pixel = image[x, y];

                        // Wyciągamy ostatni bit z koloru niebieskiego
                        int bit = pixel.B & 1;

                        // Wkładamy go do naszego bajtu
                        if (bit == 1)
                            currentByte = (byte)(currentByte | (1 << (7 - bitIndex)));

                        bitIndex++;
                        if (bitIndex == 8) // Mamy pełny bajt
                        {
                            if (currentByte == 0) // Znak STOP -> koniec wiadomości
                                return Encoding.UTF8.GetString(byteList.ToArray());

                            byteList.Add(currentByte);
                            currentByte = 0;
                            bitIndex = 0;
                        }
                    }
                }
                return "Nic nie znaleziono";
            }
        }
    }
}