# 🔐 Enigma Mesh

**Enigma Mesh** to bezpieczny, zdecentralizowany komunikator (P2P) typu "Point-to-Point", zapewniający pełną prywatność dzięki szyfrowaniu hybrydowemu. Aplikacja nie korzysta z zewnętrznych serwerów – komunikacja odbywa się bezpośrednio między użytkownikami.

![C#](https://img.shields.io/badge/C%23-.NET%208.0-purple) ![Security](https://img.shields.io/badge/Security-RSA%2BAES-blue) ![Protocol](https://img.shields.io/badge/Protocol-TCP%20Sockets-red)

## 🚀 Możliwości

* **🌐 Architektura P2P:** Brak centralnego serwera. Ty jesteś serwerem.
* **🔒 Szyfrowanie Hybrydowe:**
    * **RSA-2048:** Wymiana kluczy i autoryzacja sesji.
    * **AES-256:** Szyfrowanie treści (wiadomości, plików, dźwięku).
* **🎙️ Szyfrowane Walkie-Talkie:** Przesyłanie notatek głosowych w czasie rzeczywistym (format: *Base64 Encoded Wave*).
* **👻 Steganografia (GhostWriter):** Możliwość ukrycia tajnego tekstu w pikselach przesyłanych zdjęć (LSB modification).
* **📎 Transfer Plików:** Bezpieczne przesyłanie obrazów.

## 🛠️ Technologie

* **Język:** C# (WPF / .NET 8)
* **Sieć:** `System.Net.Sockets` (Asynchroniczny TCP)
* **Kryptografia:** `System.Security.Cryptography`
* **Audio:** Biblioteka `NAudio`
* **Grafika:** Biblioteka `SixLabors.ImageSharp`

## 📸 Jak to działa? (Steganografia)
System wykorzystuje modyfikację najmniej znaczącego bitu (LSB) kanału niebieskiego w obrazach, aby "wstrzyknąć" zaszyfrowany tekst w strukturę pliku graficznego. Dla postronnego obserwatora jest to zwykłe zdjęcie.

---
*Projekt edukacyjny stworzony w celu nauki zaawansowanych aspektów cyberbezpieczeństwa i inżynierii sieciowej.*
