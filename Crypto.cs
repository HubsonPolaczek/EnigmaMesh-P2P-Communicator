using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace EnigmaMesh
{
    public class Crypto
    {
        private RSACryptoServiceProvider _rsa;
        public string PublicKey { get; private set; }
        private string PrivateKey { get; set; }

        public Crypto()
        {
            _rsa = new RSACryptoServiceProvider(2048);
            PublicKey = _rsa.ToXmlString(false);
            PrivateKey = _rsa.ToXmlString(true);
        }

        // --- CZEŚĆ 1: RSA (Do szyfrowania kluczy) ---

        // Szyfruje małe dane (np. klucz AES) kluczem publicznym kolegi
        public static byte[] EncryptRSA(byte[] data, string partnerPublicKey)
        {
            using (var rsa = new RSACryptoServiceProvider())
            {
                rsa.FromXmlString(partnerPublicKey);
                return rsa.Encrypt(data, false);
            }
        }

        // Odszyfrowuje małe dane (np. klucz AES) naszym kluczem prywatnym
        public byte[] DecryptRSA(byte[] data)
        {
            using (var rsa = new RSACryptoServiceProvider())
            {
                rsa.FromXmlString(this.PrivateKey);
                return rsa.Decrypt(data, false);
            }
        }

        // --- CZEŚĆ 2: AES (Do szyfrowania treści) ---

        // Generuje losowy klucz AES i wektor (IV)
        public static (byte[] Key, byte[] IV) GenerateAesKeys()
        {
            using (var aes = Aes.Create())
            {
                aes.GenerateKey();
                aes.GenerateIV();
                return (aes.Key, aes.IV);
            }
        }

        public static byte[] EncryptAes(string plainText, byte[] key, byte[] iv)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.IV = iv;
                
                using (var encryptor = aes.CreateEncryptor(aes.Key, aes.IV))
                using (var ms = new MemoryStream())
                {
                    using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    using (var sw = new StreamWriter(cs))
                    {
                        sw.Write(plainText);
                    }
                    return ms.ToArray();
                }
            }
        }

        public static string DecryptAes(byte[] cipherText, byte[] key, byte[] iv)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.IV = iv;

                using (var decryptor = aes.CreateDecryptor(aes.Key, aes.IV))
                using (var ms = new MemoryStream(cipherText))
                using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                using (var sr = new StreamReader(cs))
                {
                    return sr.ReadToEnd();
                }
            }
        }
    }
}