namespace VerbsIrregulars.Models;

public class Verb
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Infinitive { get; set; } = "";
    public string PastSimple { get; set; } = "";
    public string PastParticiple { get; set; } = "";
    public string Traduccio { get; set; } = "";
    public int Examen { get; set; }
}
