using CineSense.Core.Entities;

namespace CineSense.Core.Services;

public record AuthSonucu(bool Basarili, string? Hata, User? Kullanici);
