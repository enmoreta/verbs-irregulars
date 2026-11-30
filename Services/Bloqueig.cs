using System.Security.Cryptography;
using System.Text;

namespace VerbsIrregulars.Services;

// Protecció senzilla del manteniment: només es guarda el hash SHA-256 de la contrasenya.
public class Bloqueig
{
    private const string HashContrasenya = "2f1a5b2306c88a417f821f56b15a968605ea529697ccc1196e06902eb3a59127";

    public bool Desbloquejat { get; private set; }

    public bool Desbloquejar(string? contrasenya)
    {
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(contrasenya ?? "")));
        Desbloquejat = hash == HashContrasenya;
        return Desbloquejat;
    }

    public void Bloquejar() => Desbloquejat = false;
}
