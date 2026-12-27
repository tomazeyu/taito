using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>
    /// I crediti della prossima settimana, calcolati con le stesse formule dello scatto (§3.1, B4): lavoro e pizzo
    /// entrano, poi si pagano gli stipendi finche' bastano i crediti. <see cref="NonPagati"/> maggiore di zero vuol dire
    /// che allo scatto un uomo se ne va (V15).
    /// </summary>
    public sealed record PrevisioneCrediti(
        int DenaroOra, int Lavoro, int Pizzo, int CheSiPiegano, int Uomini, int Pagati, int StipendioUomo, int DenaroDopo,
        int Contributi = 0, int IsolatiCheContribuiscono = 0, int Mantenimento = 0, IReadOnlyList<PagamentoEdificio> Edifici = null)
    {
        /// <summary>Quanto cambiano i crediti allo scatto.</summary>
        public int Saldo => DenaroDopo - DenaroOra;

        public int Entrate => Lavoro + Pizzo + Contributi;

        public int Stipendi => Pagati * StipendioUomo;

        public int NonPagati => Uomini - Pagati;

        /// <summary>Parte 3: due previsioni sono uguali se lo sono anche gli edifici, uno per uno.</summary>
        public bool Equals(PrevisioneCrediti altra) =>
            altra is not null && DenaroOra == altra.DenaroOra && Lavoro == altra.Lavoro && Pizzo == altra.Pizzo
            && CheSiPiegano == altra.CheSiPiegano && Uomini == altra.Uomini && Pagati == altra.Pagati
            && StipendioUomo == altra.StipendioUomo && DenaroDopo == altra.DenaroDopo && Contributi == altra.Contributi
            && IsolatiCheContribuiscono == altra.IsolatiCheContribuiscono && Mantenimento == altra.Mantenimento
            && System.Linq.Enumerable.SequenceEqual(Edifici ?? new List<PagamentoEdificio>(), altra.Edifici ?? new List<PagamentoEdificio>());

        public override int GetHashCode() => HashCode.Combine(DenaroOra, DenaroDopo, Contributi, Mantenimento);

        /// <summary>Parte 3: gli edifici che resterebbero chiusi perche' i crediti non bastano.</summary>
        public int EdificiChePerdi
        {
            get
            {
                int chiusi = 0;
                if (Edifici != null)
                    foreach (PagamentoEdificio e in Edifici)
                        if (e.Motivo == MotivoChiuso.CreditiInsufficienti) chiusi++;
                return chiusi;
            }
        }
    }

    // Sola lettura (passo D, parte 3): la previsione usa gli stessi metodi dello scatto, non una copia.
    public sealed partial class Partita
    {
        /// <summary>
        /// Che cosa succederebbe ai crediti della fazione se lo scatto arrivasse adesso. Non cambia niente.
        /// <paramref name="uominiInPiu"/> e <paramref name="denaroInPiu"/> servono per chiedersi "e se reclutassi?".
        /// </summary>
        public PrevisioneCrediti PrevisioneCrediti(IdFazione chi, int uominiInPiu = 0, int denaroInPiu = 0)
        {
            Fazione fazione = Fazione(chi);
            Posizione[] posizioni = Posizioni();
            int cheSiPiegano = 0;
            foreach (Isolato isolato in Quartiere.Isolati) cheSiPiegano += PaganoIlPizzo(isolato, chi, posizioni);
            int pizzo = cheSiPiegano * Parametri.CreditiPizzo;
            int uomini = UominiTotali(chi) + uominiInPiu;
            int denaro = fazione.Denaro + denaroInPiu + pizzo;
            int lavoro = 0, pagati = 0, contributi = 0, isolati = 0, mantenimento = 0;
            List<PagamentoEdificio> edifici = null;
            if (fazione.InScena)
            {
                lavoro = Parametri.CreditiLavoro;
                isolati = IsolatiCheContribuiscono(chi, posizioni);
                contributi = Contributi(chi, posizioni, scelta: true);
                denaro += lavoro + contributi;
                pagati = StipendiPagabili(denaro, uomini);
                denaro -= pagati * Parametri.StipendioUomo;

                // Parte 3: il mantenimento, dopo gli stipendi, come allo scatto.
                if (Parametri.Costruire)
                {
                    edifici = Pagamenti(chi, denaro, SettimanaInCorso + 1);
                    foreach (PagamentoEdificio e in edifici)
                        if (e.Pagato) mantenimento += e.Costo;
                    denaro -= mantenimento;
                }
            }

            return new PrevisioneCrediti(fazione.Denaro + denaroInPiu, lavoro, pizzo, cheSiPiegano, uomini, pagati,
                Parametri.StipendioUomo, denaro, contributi, isolati, mantenimento, edifici ?? new List<PagamentoEdificio>());
        }

        /// <summary>
        /// Quanti crediti a settimana renderebbe adesso il pizzo in questo isolato, se lo chiedesse la fazione:
        /// chi si piega a lei, se l'isolato e' suo (B4). Chi la segue non paga.
        /// </summary>
        public int PizzoCheRenderebbe(int isolato, IdFazione chi)
        {
            Isolato i = Quartiere.Isolati[isolato];
            int quanti = 0;
            foreach (Abitante abitante in i.Abitanti)
                if (RendeIlPizzo(i, chi, PosizioneDi(abitante))) quanti++;
            return quanti * Parametri.CreditiPizzo;
        }

        /// <summary>Chi paga il pizzo in un isolato allo scatto (B4).</summary>
        private int PaganoIlPizzo(Isolato isolato, IdFazione fazione, Posizione[] inizio)
        {
            int quanti = 0;
            foreach (Abitante abitante in isolato.Abitanti)
                if (PagaIlPizzo(isolato, fazione, inizio[abitante.Id])) quanti++;
            return quanti;
        }

        /// <summary>
        /// Regole dei crediti, 2: gli isolati tenuti dalla fazione dove chi la segue e' piu' di chi si piega a lei
        /// (a pari numero, niente).
        /// </summary>
        private int IsolatiCheContribuiscono(IdFazione fazione, Posizione[] posizioni)
        {
            int quanti = 0;
            foreach (Isolato isolato in Quartiere.Isolati)
                if (Contribuisce(isolato, fazione, posizioni)) quanti++;
            return quanti;
        }

        private static bool Contribuisce(Isolato isolato, IdFazione fazione, Posizione[] posizioni)
        {
            if (isolato.TenutoDa != fazione) return false;
            int seguono = 0, siPiegano = 0;
            foreach (Abitante abitante in isolato.Abitanti)
            {
                if (posizioni[abitante.Id].Segue(fazione)) seguono++;
                else if (posizioni[abitante.Id].SiPiega(fazione)) siPiegano++;
            }

            return seguono > siPiegano;
        }

        /// <summary>
        /// Quanti crediti di contributi darebbe adesso questo isolato alla fazione allo scatto (0 se non e' suo, se chi la
        /// segue non e' piu' di chi si piega, o se la regola e' spenta). Non cambia niente.
        /// </summary>
        public int ContributoCheRenderebbe(int isolato, IdFazione chi) =>
            Fazione(chi).InScena && Contribuisce(Quartiere.Isolati[isolato], chi, Posizioni())
                ? CreditiDellaQuota(Quartiere.Isolati[isolato].QuotaScelta)
                : 0;

        /// <summary>
        /// I crediti dei contributi allo scatto; 0 se la fazione e' fuori scena. Parte 3: con la quota, ogni isolato che
        /// contribuisce da' quanto dice la sua quota (in vigore allo scatto; <paramref name="scelta"/>: quella scelta, che
        /// allo scatto entra in vigore).
        /// </summary>
        private int Contributi(IdFazione fazione, Posizione[] posizioni, bool scelta = false)
        {
            if (!Fazione(fazione).InScena) return 0;
            if (!Parametri.QuotaPossibile) return IsolatiCheContribuiscono(fazione, posizioni) * Parametri.CreditiContributo;
            int crediti = 0;
            foreach (Isolato isolato in Quartiere.Isolati)
                if (Contribuisce(isolato, fazione, posizioni)) crediti += CreditiDellaQuota(scelta ? isolato.QuotaScelta : isolato.Quota);
            return crediti;
        }

        /// <summary>V15: si pagano gli stipendi finche' bastano i crediti.</summary>
        private int StipendiPagabili(int denaro, int uomini) => Math.Min(uomini, denaro / Parametri.StipendioUomo);
    }
}
