namespace CineSense.Core.Entities;

public class ModelSurumu
{
    public int Id { get; set; }
    public string ModelTipi { get; set; } = "DuyguAnalizi"; // "DuyguAnalizi" veya "OneriSistemi"
    public string Surum { get; set; } = "v1.0";
    public double? Accuracy { get; set; }
    public double? F1Skoru { get; set; }
    public double? Rmse { get; set; }
    public double? Mae { get; set; }
    public int VeriSayisi { get; set; }
    public DateTime EgitimTarihi { get; set; } = DateTime.UtcNow;
}