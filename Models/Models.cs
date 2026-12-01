namespace VerbsIrregulars.Models;

public class Materia
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Nom { get; set; } = "";
}

public class Activitat
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string MateriaId { get; set; } = "";
    public string Nom { get; set; } = "";
    public List<Columna> Columnes { get; set; } = [];
}

public class Columna
{
    public string Nom { get; set; } = "";
    // Si es pot ensenyar com a pista al joc.
    public bool Pista { get; set; } = true;
    // Amb opcions "a/b": true, n'hi ha prou amb una; false, cal escriure-les totes.
    public bool QualsevolOpcio { get; set; }
}

public class Examen
{
    public string ActivitatId { get; set; } = "";
    public int Numero { get; set; }
    public string Descripcio { get; set; } = "";
}

// Una fila d'una activitat: un valor per columna.
public class Fitxa
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ActivitatId { get; set; } = "";
    public int Examen { get; set; }
    public List<string> Valors { get; set; } = [];

    public string Valor(int columna) => columna < Valors.Count ? Valors[columna] : "";
}
