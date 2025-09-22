using System;
using System.Text;
using System.Security.Cryptography;
using System.Reflection;
using System.IO;
using System.Diagnostics;

using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.X509;

using LogFileWriter;

namespace WebFarePlugin.IBSNDCAPI
{
    class Encryption
    {
        AsymmetricKeyParameter publicKey;

        public enum ServiceInitiator
        {
            payment,
            framework
        }

        public Encryption (ServiceInitiator serviceInitiator)
        {
            string certificateFilePath = serviceInitiator == ServiceInitiator.payment ?
                new FileInfo(Assembly.GetExecutingAssembly().Location).Directory + "\\aiRES_PYM_Cert.cer" :
                new FileInfo(Assembly.GetExecutingAssembly().Location).Directory + "\\aiRES_FRMK_Cert.cer";

            publicKey = GetPublicKey(certificateFilePath);
        }

        public string EncryptedText (string plainText)
        {

            //Generating random nonce and initialization vector

            string nonce = GenerateNonce();
            Debug.WriteLine("nonce: " + nonce);
            string initVector = GenerateInitVector();
            Debug.WriteLine("initVector: " + initVector);

            //Encrypting the data symmetrically

            string encryptedData = EncryptSymmetric(plainText, nonce, initVector);
            Debug.WriteLine("encryptedData: " + encryptedData);

            //Encrypting the nonce asymmetrically with the public key obtained from the certificate file

            string encryptedNonce = EncryptAsymmetric(publicKey, nonce);
            Debug.WriteLine("encryptedNonce: " + encryptedNonce);

            //Hybrid String Generation

            string delimiter = "!$%####**^**%%$#~~~!!";
            string encryptedText = encryptedData + delimiter + encryptedNonce + delimiter + initVector;
            Debug.WriteLine("encryptedText: " + encryptedText);

            return encryptedText;
        }

        AsymmetricKeyParameter GetPublicKey (string certificateFilePath)
        {
            FileStream fileStream = null;
            try
            {
                fileStream = File.OpenRead(certificateFilePath);
                X509Certificate cert = new X509CertificateParser().ReadCertificate(fileStream);
                AsymmetricKeyParameter publicKey = cert.GetPublicKey();
                return publicKey;
            }
            finally
            {
                if (fileStream != null)
                    fileStream.Close();
            }
        }

        string EncryptAsymmetric(AsymmetricKeyParameter publicKey, string text)
        {
            RsaKeyParameters rsaKeyParameters = (RsaKeyParameters)publicKey;
            RSAParameters rsaParameters = new RSAParameters();
            rsaParameters.Modulus = rsaKeyParameters.Modulus.ToByteArrayUnsigned();
            rsaParameters.Exponent = rsaKeyParameters.Exponent.ToByteArrayUnsigned();
            RSACryptoServiceProvider rsa = new RSACryptoServiceProvider();
            rsa.ImportParameters(rsaParameters);

            byte[] plaintext = Encoding.UTF8.GetBytes(text);
            byte[] ciphertext = rsa.Encrypt(plaintext, false);
            string cipherresult = Convert.ToBase64String(ciphertext);

            return cipherresult;
        }

        string EncryptSymmetric (string plainText, string nonce, string initVector)
        {
            byte[] keyBytes;
            using (SHA256 hash = SHA256.Create())
                keyBytes = hash.ComputeHash(Encoding.UTF8.GetBytes(nonce));

            byte[] ivBytes = Encoding.UTF8.GetBytes(initVector);

            using (Aes aes = Aes.Create())
            {
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = keyBytes;
                aes.IV = ivBytes;
                using (ICryptoTransform cryptoTransform = aes.CreateEncryptor())
                {
                    byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
                    byte[] encryptedBytes = cryptoTransform.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
                    return Convert.ToBase64String(encryptedBytes);
                }
            }
        }

        string GenerateNonce()
        {
            return GenerateRandomText("0123456789abcdefghijklmnopqrstuvwxyz", 40);
        }
        
        string GenerateInitVector ()
        {
            return GenerateRandomText("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789abcdefghijklmnopqrstuvwxyz", 16);
        }

        string GenerateRandomText (string charset, int length)
        {
            string str = "";

            Random rand = new Random(DateTime.Now.Millisecond);
            for (int i = 0; i < length; i++)
                str += charset[rand.Next(charset.Length)];

            return str;
        }
    }

}
