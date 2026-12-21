using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Un isolato della griglia (§1.2, §2).</summary>
    public sealed class Isolato
    {
        private readonly int[] _uomini = new int[2];
        private readonly int[] _rivoltaFinoA = new int[2];

        internal Isolato(int id, int coesione, int ricchezza, Abitante[] abitanti)
        {
            Id = id;
            Coesione = coesione;
            Ricchezza = ricchezza;
            Abitanti = abitanti;
        }

        /// <summary>Da 0 a 8, per righe.</summary>
        public int Id { get; }

        public double Coesione { get; internal set; }

        public double Ricchezza { get; internal set; }

        /// <summary>Abitanti in ordine di id.</summary>
        public IReadOnlyList<Abitante> Abitanti { get; }

        /// <summary>Fazione che lo tiene; null se non e' di nessuno.</summary>
        public IdFazione? TenutoDa { get; private set; }

        /// <summary>Pizzo chiesto da chi tiene l'isolato; finisce quando l'isolato si perde (§3.3, B4).</summary>
        public bool PizzoAttivo { get; internal set; }

        public int Uomini(IdFazione fazione) => _uomini[(int)fazione];

        internal void ImpostaUomini(IdFazione fazione, int uomini) => _uomini[(int)fazione] = uomini;

        /// <summary>Vero se una rivolta impedisce alla fazione di tornare in quella settimana (V14).</summary>
        public bool ChiusoA(IdFazione fazione, int settimana) => settimana <= _rivoltaFinoA[(int)fazione];

        internal void ChiudiA(IdFazione fazione, int finoASettimana) => _rivoltaFinoA[(int)fazione] = finoASettimana;

        internal void PassaA(IdFazione? fazione)
        {
            if (TenutoDa == fazione) return;
            TenutoDa = fazione;
            PizzoAttivo = false;
        }
    }
}
