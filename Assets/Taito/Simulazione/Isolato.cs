using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Un isolato della griglia (§1.2, §2).</summary>
    public sealed class Isolato
    {
        private readonly int[] _uomini = new int[2];
        private readonly int[] _rivoltaFinoA = new int[2];
        private readonly int[] _difesoFinoA = new int[2];
        private readonly int[] _ritiratoInSettimana = new int[2];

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

        /// <summary>Vero se la fazione ha organizzato la difesa (A5) e protegge l'isolato in quella settimana (V30).</summary>
        public bool DifesoDa(IdFazione fazione, int settimana) => settimana <= _difesoFinoA[(int)fazione];

        internal void Difendi(IdFazione fazione, int finoASettimana) => _difesoFinoA[(int)fazione] = finoASettimana;

        /// <summary>L'ultima settimana difesa dalla fazione (0: mai).</summary>
        public int DifesoFinoA(IdFazione fazione) => _difesoFinoA[(int)fazione];

        /// <summary>Vero se la fazione ha perso uno scontro qui in quella settimana (V36).</summary>
        public bool RitiratoDa(IdFazione fazione, int settimana) => _ritiratoInSettimana[(int)fazione] == settimana;

        internal void Ritira(IdFazione fazione, int settimana) => _ritiratoInSettimana[(int)fazione] = settimana;

        /// <summary>V46: fino a questa settimana la paura dal presidio del rivale cresce piu' in fretta.</summary>
        public int FabbricaChiusaFinoA { get; internal set; }

        /// <summary>Una copia indipendente con gli abitanti gia' copiati, per l'anteprima delle azioni (T29).</summary>
        internal Isolato Copia(Abitante[] abitanti)
        {
            var copia = new Isolato(Id, 0, 0, abitanti)
            {
                Coesione = Coesione,
                Ricchezza = Ricchezza,
                TenutoDa = TenutoDa,
                PizzoAttivo = PizzoAttivo,
                FabbricaChiusaFinoA = FabbricaChiusaFinoA
            };
            System.Array.Copy(_uomini, copia._uomini, 2);
            System.Array.Copy(_rivoltaFinoA, copia._rivoltaFinoA, 2);
            System.Array.Copy(_difesoFinoA, copia._difesoFinoA, 2);
            System.Array.Copy(_ritiratoInSettimana, copia._ritiratoInSettimana, 2);
            return copia;
        }

        internal void PassaA(IdFazione? fazione)
        {
            if (TenutoDa == fazione) return;
            TenutoDa = fazione;
            PizzoAttivo = false;
        }
    }
}
