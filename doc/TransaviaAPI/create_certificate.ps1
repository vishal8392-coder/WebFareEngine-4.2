param(
    $name = "examplename",
    $environment = "Acceptance",
    $targetPath = "C:\Certificates\", 
    $password = $(Throw "Password required.")
)
 
$certName = $name + "-" + $environment
$pathToPublicKey = $targetPath + $certName + "-public.cer"
$pathToPrivateKey = $targetPath + $certName + "-private.pfx"
 
$certProps = @{
    Subject = "CN=" + $certName
    KeyLength = 2048
    KeyAlgorithm = "RSA"
    Provider = "Microsoft Enhanced RSA and AES Cryptographic Provider"
    HashAlgorithm = "SHA256"  # Specify SHA-256 here
}
 
# Create a certificate
$cert = New-SelfSignedCertificate @certProps
 
# Export private key
$exportPassword = ConvertTo-SecureString -String $password -Force -AsPlainText
Export-PfxCertificate -FilePath $pathToPrivateKey -Cert $cert -Password $exportPassword
 
# Export public key
Export-Certificate -Cert $cert -FilePath $pathToPublicKey