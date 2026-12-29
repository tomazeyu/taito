using System;

namespace Taito.Simulazione
{
    // Fermento 1.0 e 1.0b: il fondo dell'isolato a caselle, gli edifici piccoli, ampliare, le macerie.
    // [ispirata a: SimCity, le zone di taglia diversa] Con CaselleEPiccoli spento restano i 2 lotti: tutto ne prende uno,
    // il supermercato tutti e due. Con DemolireConMacerie spento demolire e' gratis in crediti e non lascia macerie.
    public sealed partial class Partita
    {
        /// <summary>Le caselle del fondo di un isolato (spento CaselleEPiccoli: i lotti).</summary>
        public int NumeroCaselle => Parametri.Caselle;

        /// <summary>Quante caselle prende un edificio intero: una meta' (spento CaselleEPiccoli, un lotto).</summary>
        public int LarghezzaIntero => Parametri.CaselleEPiccoli ? 2 : 1;

        /// <summary>Le caselle occupate dall'edificio, anche dall'ampliamento in cantiere.</summary>
        public int Larghezza(Edificio e) => !Parametri.CaselleEPiccoli ? 1 : e.NatoPiccolo && e.AmpliatoDa == 0 ? 1 : 2;

        /// <summary>Le caselle occupate dal parco (anche in cantiere); 0 se non c'e'.</summary>
        public int LarghezzaParco(Isolato i) =>
            i.ParcoProntoDa == 0 ? 0 : !Parametri.CaselleEPiccoli ? 1 : i.ParcoNatoPiccolo && i.ParcoAmpliatoDa == 0 ? 1 : 2;

        /// <summary>Le caselle occupate dall'attivita' (bancarella e bottega nessuna).</summary>
        public int Larghezza(Attivita a) => a.Casella < 0 ? 0 : a.Larghezza;

        /// <summary>Chi occupa ogni casella: parco, edifici, attivita' (anche in cantiere).</summary>
        public bool[] Occupate(Isolato isolato)
        {
            var occupate = new bool[NumeroCaselle];
            void Segna(int da, int quante)
            {
                for (int c = da; c < da + quante && c < occupate.Length; c++)
                    if (c >= 0) occupate[c] = true;
            }

            if (isolato.ParcoProntoDa != 0) Segna(isolato.LottoParco, LarghezzaParco(isolato));
            foreach (Edificio e in isolato.Edifici) Segna(e.Lotto, Larghezza(e));
            foreach (Attivita a in isolato.Attivita) Segna(a.Casella, Larghezza(a));
            for (int c = 0; c < occupate.Length; c++)
                if (isolato.Palazzo(c)) occupate[c] = true; // T64: il palazzo dell'investitore
            return occupate;
        }

        public bool CasellaOccupata(Isolato isolato, int casella) =>
            casella >= 0 && casella < NumeroCaselle && Occupate(isolato)[casella];

        /// <summary>Le caselle libere nell'isolato.</summary>
        public int CaselleLibere(Isolato isolato)
        {
            int libere = 0;
            foreach (bool o in Occupate(isolato))
                if (!o) libere++;
            return libere;
        }

        /// <summary>
        /// La casella di partenza per qualcosa largo cosi', senza casella indicata (il rivale, le partite di prima): un
        /// intero nella prima meta' libera; un piccolo prima nelle meta' gia' iniziate, cosi' gli interi trovano spazio;
        /// tutte le caselle solo se sono tutte libere. -1 se non c'e' posto.
        /// </summary>
        public int PrimaCasellaPer(Isolato isolato, int larghezza)
        {
            bool[] o = Occupate(isolato);
            int n = o.Length;
            if (larghezza <= 0) return -1;
            if (larghezza >= n) return Array.TrueForAll(o, x => !x) ? 0 : -1;
            if (larghezza == 1)
            {
                if (Parametri.CaselleEPiccoli)
                    for (int c = 0; c < n; c++)
                        if (!o[c] && o[c ^ 1]) return c; // la meta' e' gia' iniziata
                for (int c = 0; c < n; c++)
                    if (!o[c]) return c;
                return -1;
            }

            for (int c = 0; c + larghezza <= n; c += larghezza)
            {
                bool libera = true;
                for (int k = c; k < c + larghezza; k++) libera &= !o[k];
                if (libera) return c;
            }

            return -1;
        }

        public bool CePosto(Isolato isolato, int larghezza) => larghezza <= 0 || PrimaCasellaPer(isolato, larghezza) >= 0;

        /// <summary>Dove partirebbe qualcosa largo cosi' cliccando la casella: un intero prende la sua meta'.</summary>
        public int PartenzaDa(int casella, int larghezza) =>
            larghezza >= NumeroCaselle ? 0 : larghezza == 2 ? casella / 2 * 2 : casella;

        /// <summary>
        /// La casella chiesta (in Quanti, casella + 1; 0 la prima adatta) per qualcosa largo cosi': valida e libera?
        /// </summary>
        private MotivoRifiuto CasellaChiesta(int quanti, Isolato isolato, int larghezza)
        {
            if (quanti <= 0) return CePosto(isolato, larghezza) ? MotivoRifiuto.Nessuno : MotivoRifiuto.LottiPieni;
            if (quanti > NumeroCaselle) return MotivoRifiuto.BersaglioNonValido;
            bool[] o = Occupate(isolato);
            int da = PartenzaDa(quanti - 1, larghezza);
            for (int c = da; c < da + larghezza; c++)
                if (c >= o.Length || o[c])
                    return larghezza > 1 && Parametri.CaselleEPiccoli ? MotivoRifiuto.MetaOccupata : MotivoRifiuto.LottoOccupato;
            return MotivoRifiuto.Nessuno;
        }

        /// <summary>Dove va: la casella chiesta (la sua meta' per un intero) o la prima adatta.</summary>
        private int CasellaDi(int quanti, Isolato isolato, int larghezza) =>
            quanti > 0 ? PartenzaDa(quanti - 1, larghezza) : Math.Max(0, PrimaCasellaPer(isolato, larghezza));

        /// <summary>Le caselle libere della meta' (un intero ci starebbe), per il menu: -1 se nessuna meta' e' libera.</summary>
        public int MetaLibera(Isolato isolato) => PrimaCasellaPer(isolato, LarghezzaIntero);

        // ------------------------------------------------------------------ piccoli

        /// <summary>Ha la versione piccola: parco, ambulatorio, scuola (parte 2: centro, campo, mensa). Non clinica e polizia.</summary>
        public static bool HaVersionePiccola(TipoEdificio tipo) =>
            tipo == TipoEdificio.Parco || tipo == TipoEdificio.Ambulatorio || tipo == TipoEdificio.Scuola
            || tipo == TipoEdificio.CentroSociale || tipo == TipoEdificio.CampoSportivo || tipo == TipoEdificio.Mensa;

        /// <summary>Meta' (QuotaPiccolo), arrotondato per eccesso: costi, tempo, settimane, mantenimento.</summary>
        public int Dimezza(int valore) => (int)Math.Ceiling(valore * Parametri.QuotaPiccolo - 1e-9);

        /// <summary>L'effetto del piccolo: meta', senza arrotondare.</summary>
        internal double EffettoPiccolo(double valore) => valore * Parametri.QuotaPiccolo;

        /// <summary>La larghezza di cio' che l'azione costruisce.</summary>
        private int LarghezzaAzione(Azione azione) => azione.EPiccolo && Parametri.CaselleEPiccoli ? 1 : LarghezzaIntero;

        // ------------------------------------------------------------------ ampliare

        private MotivoRifiuto RequisitiAmpliare(Azione azione, Isolato isolato)
        {
            if (!Parametri.CaselleEPiccoli || isolato == null || azione.Quanti < 0 || azione.Quanti > (int)UltimoEdificio)
                return MotivoRifiuto.BersaglioNonValido;
            if (isolato.TenutoDa != azione.Chi) return MotivoRifiuto.IsolatoNonTuo;
            var tipo = (TipoEdificio)azione.Quanti;
            int casella;
            if (tipo == TipoEdificio.Parco)
            {
                if (isolato.ParcoProntoDa == 0 || !isolato.ParcoNatoPiccolo || isolato.ParcoAmpliatoDa != 0) return MotivoRifiuto.NienteDaAmpliare;
                casella = isolato.LottoParco;
            }
            else
            {
                Edificio e = isolato.Edificio(tipo);
                if (e == null || !e.NatoPiccolo || e.AmpliatoDa != 0) return MotivoRifiuto.NienteDaAmpliare;
                casella = e.Lotto;
            }

            return CasellaOccupata(isolato, casella ^ 1) ? MotivoRifiuto.CasellaAccantoOccupata : MotivoRifiuto.Nessuno;
        }

        /// <summary>Ampliare: l'altra meta' del costo e del tempo dell'intero (a pagamento per gli edifici, come il piccolo).</summary>
        private (int Tempo, int Denaro) CostoAmpliare(Azione azione)
        {
            var tipo = (TipoEdificio)Math.Max(0, azione.Quanti);
            TipoAzione pagato = tipo == TipoEdificio.Parco ? TipoAzione.ParcoAPagamento
                : tipo == TipoEdificio.Ambulatorio ? TipoAzione.AmbulatorioAPagamento
                : tipo == TipoEdificio.CentroSociale ? TipoAzione.CentroSocialeAPagamento
                : tipo == TipoEdificio.CampoSportivo ? TipoAzione.CampoSportivoAPagamento
                : tipo == TipoEdificio.Mensa ? TipoAzione.MensaAPagamento
                : TipoAzione.ScuolaAPagamento;
            (int tempo, int denaro) = CostoIntero(pagato);
            return (tempo - Dimezza(tempo), denaro - Dimezza(denaro));
        }

        /// <summary>L'ampliamento: l'altra casella della meta', pronto dopo l'altra meta' delle settimane.</summary>
        private void Amplia(Isolato isolato, TipoEdificio tipo)
        {
            int settimane = tipo == TipoEdificio.Parco ? Parametri.SettimaneParco : SettimaneDi(tipo);
            int resto = Math.Max(1, settimane - Dimezza(settimane));
            if (tipo == TipoEdificio.Parco)
            {
                isolato.ParcoAmpliatoDa = SettimanaInCorso + resto;
                isolato.LottoParco = isolato.LottoParco / 2 * 2;
            }
            else
            {
                Edificio e = isolato.Edificio(tipo);
                e.AmpliatoDa = SettimanaInCorso + resto;
                e.Lotto = e.Lotto / 2 * 2;
            }

            SgomberaSotto(isolato);
        }

        // ------------------------------------------------------------------ macerie

        /// <summary>Le macerie spariscono dove si costruisce, dall'inizio del cantiere.</summary>
        private void SgomberaSotto(Isolato isolato)
        {
            bool[] o = Occupate(isolato);
            bool cambiato = false;
            for (int c = 0; c < o.Length; c++)
                if (o[c] && isolato.Macerie(c))
                {
                    isolato.ImpostaMacerie(c, false);
                    cambiato = true;
                }

            if (cambiato) AggiornaAmbienti();
        }

        /// <summary>Le caselle liberate diventano macerie (se la regola e' accesa).</summary>
        private void LasciaMacerie(Isolato isolato, int da, int quante)
        {
            if (!Parametri.DemolireConMacerie) return;
            for (int c = da; c < da + quante; c++) isolato.ImpostaMacerie(c, true);
            AggiornaAmbienti();
        }

        /// <summary>Ambiente in meno dalle macerie (spento CaselleEPiccoli un lotto vale due caselle).</summary>
        public double AmbienteDalleMacerie(Isolato isolato) =>
            !Parametri.DemolireConMacerie ? 0
            : isolato.CaselleConMacerie * Parametri.AmbienteMaceriePerCasella * (Parametri.CaselleEPiccoli ? 1 : 2);

        /// <summary>Sgombera tutte le macerie dell'isolato (parte 2: illuminare e ripulire).</summary>
        internal void SgomberaMacerie(Isolato isolato)
        {
            for (int c = 0; c < Isolato.CaselleMassime; c++) isolato.ImpostaMacerie(c, false);
            AggiornaAmbienti();
        }
    }
}
