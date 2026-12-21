// Da Kyoudou, commit e477816, src/Kyoudou.Core/IRng.cs
namespace Taito.Simulazione
{
    /// <summary>Generatore di numeri casuali deterministico usato da tutto il Core.</summary>
    public interface IRng
    {
        /// <summary>Numero uniforme in [0, 1).</summary>
        double ProssimoDouble();

        /// <summary>Intero uniforme in [0, max).</summary>
        int ProssimoIntero(int max);

        /// <summary>Numero con distribuzione normale standard N(0, 1).</summary>
        double ProssimaGaussiana();
    }
}
