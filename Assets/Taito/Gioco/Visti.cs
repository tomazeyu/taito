using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    /// <summary>
    /// Fermento 3c: quello che il giocatore vede, con gli incerti (<see cref="Partita.Incerto"/>) fuori dai conti. Chi teme
    /// il rivale non dice da che parte sta: non conta "con te" ne' "col rivale"; il suo sostegno verso di te vale il centro
    /// dell'intervallo che vedi. Le regole usano sempre il valore vero. C# puro.
    /// </summary>
    public static class Visti
    {
        /// <summary>Sta con la fazione e lo si sa: gli incerti mai.</summary>
        public static bool StaCon(Partita p, Abitante a, IdFazione f) => !p.Incerto(a) && p.PosizioneDi(a).StaCon(f);

        public static int Incerti(Partita p, int isolato) => p.Quartiere.Isolati[isolato].Abitanti.Count(p.Incerto);

        /// <summary>Il valore che si vede: per un incerto il sostegno verso di te e' il centro del suo intervallo.</summary>
        public static double Valore(Partita p, Abitante a, Grandezza grandezza, IdFazione verso)
        {
            if (grandezza != Grandezza.Sostegno || verso != IdFazione.Giocatore || !p.Incerto(a)) return a.Valore(grandezza, verso);
            (int da, int fino) = p.IntervalloIncerto(a);
            return (da + fino) / 2.0;
        }
    }
}
