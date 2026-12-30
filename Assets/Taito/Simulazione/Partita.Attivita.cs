using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>Fermento 1: che cosa e' una riga del conto degli affari.</summary>
    public enum TipoVoceAffari
    {
        /// <summary>La resa di un'attivita' tua (prima del pizzo alla banda).</summary>
        Resa,
        /// <summary>1a: un negozio indipendente in un isolato tuo.</summary>
        NegozioIndipendente,
        /// <summary>1b: un terzo della resa alla banda che tiene l'isolato (negativa).</summary>
        PizzoAllaBanda,
        /// <summary>1b: per la banda, il pizzo dalle attivita' dell'altro nei suoi isolati.</summary>
        PizzoDalleAttivita,
        /// <summary>1b: la perdita di un'attivita' in crisi (uscita).</summary>
        Perdita,
        /// <summary>1c: i clienti pagati (uscita).</summary>
        Clienti,
        /// <summary>1g: la rata del prestito (uscita).</summary>
        Rata,
        /// <summary>2e: un collaboratore (uscita); Attivita e' l'abitante.</summary>
        Collaboratore,

        /// <summary>T61: un incarico (uscita); Attivita e' il militante, Isolato quello affidato.</summary>
        Incarico,

        /// <summary>T64: il fornitore, in piu' o in meno a settimana per le tue attivita'.</summary>
        Fornitore,

        /// <summary>T64: il debito con il fornitore, alla sua settimana (uscita).</summary>
        DebitoFornitore
    }

    /// <summary>Una riga del conto degli affari: entrata se Crediti &gt; 0, uscita se &lt; 0. Attivita' -1: nessuna.</summary>
    public sealed record VoceAffari(TipoVoceAffari Tipo, int Isolato, int Attivita, int Crediti)
    {
        public bool Uscita => Tipo == TipoVoceAffari.Perdita || Tipo == TipoVoceAffari.Clienti || Tipo == TipoVoceAffari.Rata
                              || Tipo == TipoVoceAffari.Collaboratore || Tipo == TipoVoceAffari.Incarico
                              || Tipo == TipoVoceAffari.DebitoFornitore || (Tipo == TipoVoceAffari.Fornitore && Crediti < 0); // T64
    }

    /// <summary>
    /// Quanto rende un'attivita' e perche' (per la scheda): base del livello, ricchezza (solo commercio), posti occupati,
    /// supermercato vicino, crisi, chiusura, sciopero, copertura, pizzo alla banda. <see cref="Lorda"/> prima del pizzo.
    /// </summary>
    public sealed record ResaAttivita(
        double Base, double FattoreRicchezza, int Occupati, int Posti, bool Soffocata, bool Crisi, bool Chiusa, bool Sciopero,
        int Copertura, int Lorda, int Pizzo, int Perdita)
    {
        public int Netta => Lorda - Pizzo;
    }

    // Fermento 1a-1g: negozi indipendenti, attivita', lavora per te, supermercato, scioperi, bancarotta, copertura, prestiti.
    // Con NegoziIndipendenti, AttivitaPossibili, LavoraPerTe, SupermercatoSoffoca, Scioperi, Bancarotta,
    // CoperturaPossibile e PrestitiPossibili spenti niente di qui cambia la partita.
    public sealed partial class Partita
    {
        /// <summary>Per i negozi indipendenti: un generatore a parte, ricavato dal seme (non tocca gli altri sorteggi).</summary>
        private const int SemeDeiNegozi = 0x6E3A1C55;

        private IRng _rngNegozi;
        private int _prossimaAttivita;
        private int _negoziNati;
        private int _negoziChiusi;

        /// <summary>1a: le bancarelle indipendenti nate durante la partita (i 3 negozi iniziali no).</summary>
        public int NegoziNati => _negoziNati;

        /// <summary>1a, 1d: gli indipendenti chiusi (qualita' cattiva o supermercato).</summary>
        public int NegoziChiusi => _negoziChiusi;

        // ------------------------------------------------------------------ lettura

        /// <summary>Tutte le attivita' del quartiere, isolato per isolato, in ordine di apertura.</summary>
        public IEnumerable<Attivita> TutteLeAttivita()
        {
            foreach (Isolato isolato in Quartiere.Isolati)
                foreach (Attivita a in isolato.Attivita)
                    yield return a;
        }

        public Attivita AttivitaConId(int id)
        {
            foreach (Attivita a in TutteLeAttivita())
                if (a.Id == id) return a;
            return null;
        }

        /// <summary>Le attivita' della fazione nell'isolato.</summary>
        public int AttivitaDi(Isolato isolato, IdFazione chi)
        {
            int quante = 0;
            foreach (Attivita a in isolato.Attivita)
                if (a.Di == chi) quante++;
            return quante;
        }

        public bool HaAttivita(IdFazione chi)
        {
            foreach (Attivita a in TutteLeAttivita())
                if (a.Di == chi) return true;
            return false;
        }

        /// <summary>L'attivita' dove lavora (o compra) l'abitante; null nessuna.</summary>
        public Attivita DoveLavora(Abitante abitante) => abitante.ImpiegoIn < 0 ? null : AttivitaConId(abitante.ImpiegoIn);

        /// <summary>L'abitante gestisce un negozio indipendente.</summary>
        public bool EGestore(Abitante abitante)
        {
            foreach (Attivita a in TutteLeAttivita())
                if (a.Indipendente && a.Gestore == abitante.Id) return true;
            return false;
        }

        public int Posti(Ramo ramo, int livello)
        {
            ParametriSimulazione p = Parametri;
            switch (livello)
            {
                case 1: return ramo == Ramo.Commercio ? p.PostiBancarella : p.PostiBottega;
                case 2: return ramo == Ramo.Commercio ? p.PostiNegozio : p.PostiLaboratorio;
                case 3: return ramo == Ramo.Commercio ? p.PostiSupermercato : p.PostiOfficina;
                default: return 0;
            }
        }

        public (int Costo, int Tempo, int Settimane) CostoLivello(Ramo ramo, int livello)
        {
            ParametriSimulazione p = Parametri;
            bool c = ramo == Ramo.Commercio;
            switch (livello)
            {
                case 1: return c ? (CostoPiccolaAttivita(p.CostoBancarella), p.TempoBancarella, p.SettimaneBancarella)
                    : (CostoPiccolaAttivita(p.CostoBottega), p.TempoBottega, p.SettimaneBottega); // T62
                case 2: return c ? (p.CostoNegozio, p.TempoNegozio, p.SettimaneNegozio) : (p.CostoLaboratorio, p.TempoLaboratorio, p.SettimaneLaboratorio);
                default: return c ? (p.CostoSupermercato, p.TempoSupermercato, p.SettimaneSupermercato) : (p.CostoOfficina, p.TempoOfficina, p.SettimaneOfficina);
            }
        }

        public double RendeBase(Ramo ramo, int livello)
        {
            ParametriSimulazione p = Parametri;
            switch (livello)
            {
                case 1: return ramo == Ramo.Commercio ? p.RendeBancarella : p.RendeBottega;
                case 2: return ramo == Ramo.Commercio ? p.RendeNegozio : p.RendeLaboratorio;
                case 3: return ramo == Ramo.Commercio ? p.RendeSupermercato : p.RendeOfficina;
                default: return 0;
            }
        }

        private int PerditaInCrisi(Ramo ramo, int livello)
        {
            ParametriSimulazione p = Parametri;
            switch (livello)
            {
                case 2: return ramo == Ramo.Commercio ? p.PerditaCrisiNegozio : p.PerditaCrisiLaboratorio;
                case 3: return ramo == Ramo.Commercio ? p.PerditaCrisiSupermercato : p.PerditaCrisiOfficina;
                default: return 0;
            }
        }

        /// <summary>Le caselle che un livello occupa (bancarella e bottega nessuna; spento CaselleEPiccoli: lotti).</summary>
        public int LarghezzaLivello(Ramo ramo, int livello) =>
            livello <= 1 ? 0 : livello == 2 ? 1 : ramo == Ramo.Commercio ? NumeroCaselle : LarghezzaIntero;

        /// <summary>1b: in crisi in quella settimana (commercio povero o fabbrica chiusa nell'isolato).</summary>
        public bool InCrisi(Attivita a, int settimana)
        {
            Isolato isolato = Quartiere.Isolati[a.Isolato];
            return a.Ramo == Ramo.Commercio && isolato.Ricchezza < Parametri.RicchezzaCrisiCommercio
                   || isolato.FabbricaChiusaFinoA >= settimana;
        }

        /// <summary>1d: un supermercato aperto nell'isolato o in un confinante soffoca bancarelle e negozi.</summary>
        public bool Soffocata(Attivita a, int settimana)
        {
            if (!Parametri.SupermercatoSoffoca || a.Ramo != Ramo.Commercio || a.LivelloPronto(settimana) >= 3) return false;
            return SupermercatoVicino(a.Isolato, settimana);
        }

        public bool SupermercatoVicino(int isolato, int settimana)
        {
            foreach (Isolato vicino in Quartiere.Isolati)
            {
                if (vicino.Id != isolato && !Rete.Confinanti(isolato, vicino.Id)) continue;
                foreach (Attivita s in vicino.Attivita)
                    if (s.Ramo == Ramo.Commercio && s.LivelloPronto(settimana) == 3 && !s.Accordo) return true; // fermento 4
            }

            return false;
        }

        /// <summary>1b, 1d, 1e, 1f: quanto rende adesso l'attivita' (di una fazione) e perche'.</summary>
        public ResaAttivita Resa(Attivita a)
        {
            int settimana = SettimanaInCorso;
            int livello = a.LivelloPronto(settimana);
            Isolato isolato = Quartiere.Isolati[a.Isolato];
            double rende = RendeBase(a.Ramo, livello);
            double ricchezza = a.Ramo == Ramo.Commercio ? 0.5 + isolato.Ricchezza / 100.0 : 1;
            int posti = Posti(a.Ramo, livello);
            int occupati = 0;
            foreach (int id in a.Dipendenti)
                if (!Quartiere.Abitanti[id].InSciopero) occupati++;
            bool soffocata = Soffocata(a, settimana);
            bool crisi = livello > 0 && InCrisi(a, settimana);
            bool chiusa = a.Chiusa(settimana);
            bool sciopero = a.InSciopero;
            int copertura = a.Copertura && Parametri.CoperturaPossibile && livello > 0 && !chiusa && !sciopero ? Parametri.CreditiCopertura : 0;

            int lorda = 0;
            if (livello > 0 && !crisi && !chiusa && !sciopero && posti > 0)
            {
                double valore = rende * ricchezza * Math.Min(occupati, posti) / posti * (soffocata ? Parametri.QuotaSoffocati : 1)
                                * (a.Accordo ? Parametri.QuotaAccordo : 1); // fermento 4
                lorda = (int)Math.Round(valore, MidpointRounding.AwayFromZero);
            }

            lorda += copertura;
            if (FermaPerIlFornitore(a)) lorda = 0; // T64: il debito del fornitore non pagato
            int pizzo = PagaIlPizzoAllaBanda(a, isolato) ? (int)Math.Floor(lorda * Parametri.QuotaPizzoAttivita + 1e-9) : 0;
            int perdita = crisi ? PerditaInCrisi(a.Ramo, livello) : 0;
            return new ResaAttivita(rende, ricchezza, occupati, posti, soffocata, crisi, chiusa, sciopero, copertura, lorda, pizzo, perdita);
        }

        /// <summary>1b: un'attivita' in un isolato tenuto dalla banda rivale (non sua) le paga un terzo della resa.</summary>
        private bool PagaIlPizzoAllaBanda(Attivita a, Isolato isolato) =>
            a.Di != null && isolato.TenutoDa != null && isolato.TenutoDa != a.Di
            && BandaRivale(isolato.TenutoDa.Value);

        private bool BandaRivale(IdFazione id) => id == IdFazione.Rivale && Rivale == TipoRivale.BandaDelMercato;

        /// <summary>1a, 1d: quanto rende un negozio indipendente a chi tiene l'isolato (0 se nessuno o in crisi).</summary>
        public int RendeIndipendente(Attivita a)
        {
            int settimana = SettimanaInCorso;
            Isolato isolato = Quartiere.Isolati[a.Isolato];
            if (!a.Indipendente || isolato.TenutoDa == null || !a.Pronta(settimana) || InCrisi(a, settimana)) return 0;
            double rende = isolato.PizzoAttivo ? Parametri.CreditiNegozioIndipendenteConPizzo : Parametri.CreditiNegozioIndipendente;
            if (Soffocata(a, settimana)) rende *= Parametri.QuotaSoffocati;
            return (int)Math.Round(rende, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Il conto degli affari della fazione se lo scatto arrivasse adesso: le entrate (rese, negozi indipendenti, pizzo)
        /// e le uscite (perdite, clienti, rata), nell'ordine in cui lo scatto le paga. Sola lettura.
        /// </summary>
        public List<VoceAffari> ContoAffari(IdFazione chi)
        {
            var voci = new List<VoceAffari>();
            if (!Parametri.Attivita && !Parametri.PrestitiPossibili && !Parametri.CollaboratoriPossibili && !Parametri.Affidare
                && !Parametri.SituazioniDeiQuartieri) return voci;
            var uscite = new List<VoceAffari>();
            foreach (Isolato isolato in Quartiere.Isolati)
                foreach (Attivita a in isolato.Attivita)
                {
                    if (a.Di == chi)
                    {
                        ResaAttivita r = Resa(a);
                        if (r.Lorda > 0) voci.Add(new VoceAffari(TipoVoceAffari.Resa, isolato.Id, a.Id, r.Lorda));
                        if (r.Pizzo > 0) voci.Add(new VoceAffari(TipoVoceAffari.PizzoAllaBanda, isolato.Id, a.Id, -r.Pizzo));
                        if (r.Perdita > 0) uscite.Add(new VoceAffari(TipoVoceAffari.Perdita, isolato.Id, a.Id, -r.Perdita));
                        if (a.Clienti.Count > 0)
                            uscite.Add(new VoceAffari(TipoVoceAffari.Clienti, isolato.Id, a.Id, -a.Clienti.Count * Parametri.CreditiCliente));
                    }
                    else if (a.Indipendente && isolato.TenutoDa == chi)
                    {
                        int rende = RendeIndipendente(a);
                        if (rende > 0) voci.Add(new VoceAffari(TipoVoceAffari.NegozioIndipendente, isolato.Id, a.Id, rende));
                    }
                    else if (a.Di != null && isolato.TenutoDa == chi && PagaIlPizzoAllaBanda(a, isolato))
                    {
                        int pizzo = Resa(a).Pizzo;
                        if (pizzo > 0) voci.Add(new VoceAffari(TipoVoceAffari.PizzoDalleAttivita, isolato.Id, a.Id, pizzo));
                    }
                }

            Prestito prestito = Fazione(chi).Prestito;
            if (prestito != null) uscite.Add(new VoceAffari(TipoVoceAffari.Rata, -1, -1, -prestito.Rata));
            VociDeiCollaboratori(chi, uscite); // fermento 2e
            VociDegliIncarichi(chi, uscite); // T61
            VociDelFornitore(chi, voci, uscite); // T64
            voci.AddRange(uscite);
            return voci;
        }

        public static int Entrate(IReadOnlyList<VoceAffari> voci)
        {
            int somma = 0;
            foreach (VoceAffari v in voci)
                if (!v.Uscita) somma += v.Crediti;
            return somma;
        }

        // ------------------------------------------------------------------ inizio partita

        /// <summary>1a: 3 negozi in isolati diversi, a caso (generatore a parte), ognuno con il suo gestore.</summary>
        private void PreparaINegozi()
        {
            _rngNegozi = new Rng(Impostazioni.Seme ^ SemeDeiNegozi);
            if (!Parametri.NegoziIndipendenti) return;
            var isolati = new List<Isolato>(Quartiere.Isolati);
            for (int n = 0; n < Parametri.NegoziIniziali && isolati.Count > 0; n++)
            {
                Isolato isolato = isolati[_rngNegozi.ProssimoIntero(isolati.Count)];
                isolati.Remove(isolato);
                ApreIndipendente(isolato, 2, prontaDa: 0);
            }
        }

        private Attivita ApreIndipendente(Isolato isolato, int livello, int prontaDa)
        {
            var a = new Attivita(_prossimaAttivita++, Ramo.Commercio, null, isolato.Id, livello, prontaDa)
            {
                Gestore = ScegliGestore(isolato)
            };
            if (livello >= 2)
            {
                a.Casella = PrimaCasellaPer(isolato, 1);
                a.Larghezza = 1;
            }

            isolato.Aggiungi(a);
            return a;
        }

        private int ScegliGestore(Isolato isolato)
        {
            var liberi = new List<Abitante>();
            foreach (Abitante abitante in isolato.Abitanti)
                if (abitante.Impiego == Impiego.Nessuno && !EGestore(abitante)) liberi.Add(abitante);
            return liberi.Count == 0 ? -1 : liberi[_rngNegozi.ProssimoIntero(liberi.Count)].Id;
        }

        // ------------------------------------------------------------------ azioni

        private (int Tempo, int Denaro) CostoAttivita(Azione azione)
        {
            ParametriSimulazione p = Parametri;
            Attivita a = azione.Da >= 0 ? AttivitaConId(azione.Da) : null;
            switch (azione.Tipo)
            {
                case TipoAzione.ApriBancarella: return (p.TempoBancarella, CostoPiccolaAttivita(p.CostoBancarella)); // T62
                case TipoAzione.ApriBottega: return (p.TempoBottega, CostoPiccolaAttivita(p.CostoBottega));
                case TipoAzione.IngrandireAttivita:
                {
                    if (a == null || a.Livello >= 3) return (p.TempoNegozio, p.CostoNegozio);
                    (int costo, int tempo, _) = CostoLivello(a.Ramo, a.Livello + 1);
                    return (tempo, costo);
                }
                case TipoAzione.ComprareNegozio: return (p.TempoComprareNegozio, p.CostoComprareNegozio);
                case TipoAzione.VendereAttivita: return (p.TempoVendere, 0);
                case TipoAzione.DemolireAttivita:
                {
                    if (!p.DemolireConMacerie) return (p.TempoDemolire, 0);
                    bool grande = a != null && a.Livello >= 3; // officina e supermercato come un intero
                    return (p.TempoDemolire, grande ? p.CostoDemolire : Dimezza(p.CostoDemolire));
                }
                case TipoAzione.Assumere: return (p.TempoAssumere, StrappaUnDipendente(azione) ? p.CostoStrappare : 0); // rivale vivo 2.3
                case TipoAzione.PrendereCliente: return (p.TempoCliente, 0);
                case TipoAzione.Licenziare: return (0, 0);
                case TipoAzione.RisolvereSciopero:
                    return azione.Quanti == 0 && a != null ? (0, p.CostoScioperoATesta * a.Dipendenti.Count) : (0, 0);
                default: return (0, 0); // Copertura, ChiedereUnPrestito
            }
        }

        private MotivoRifiuto RequisitiAttivita(Azione azione)
        {
            ParametriSimulazione p = Parametri;
            IdFazione chi = azione.Chi;
            int settimana = SettimanaInCorso;
            Isolato isolato = IsolatoValido(azione.Bersaglio);
            Abitante abitante = AbitanteValido(azione.Bersaglio);
            Attivita a = azione.Da >= 0 ? AttivitaConId(azione.Da) : null;

            switch (azione.Tipo)
            {
                case TipoAzione.ApriBancarella:
                case TipoAzione.ApriBottega:
                {
                    if (!p.AttivitaPossibili || isolato == null) return MotivoRifiuto.BersaglioNonValido;
                    if (isolato.TenutoDa == Altra(chi)) return MotivoRifiuto.IsolatoDelRivale;
                    if (AttivitaDi(isolato, chi) >= p.AttivitaPerIsolato) return MotivoRifiuto.TroppeAttivita;
                    Ramo ramo = azione.Tipo == TipoAzione.ApriBancarella ? Ramo.Commercio : Ramo.Artigianato;
                    foreach (Attivita altra in isolato.Attivita)
                        if (altra.Di == chi && altra.Ramo == ramo && altra.Livello == 1) return MotivoRifiuto.AttivitaGiaPresente;
                    return MotivoRifiuto.Nessuno;
                }

                case TipoAzione.IngrandireAttivita:
                {
                    if (!p.AttivitaPossibili || isolato == null) return MotivoRifiuto.BersaglioNonValido;
                    if (a == null || a.Di != chi || a.Isolato != isolato.Id) return MotivoRifiuto.AttivitaNonValida;
                    if (a.Livello >= 3 || a.InCantiere(settimana)) return MotivoRifiuto.AttivitaAlMassimo;
                    if (isolato.TenutoDa == Altra(chi)) return MotivoRifiuto.AttivitaBloccata;
                    int servono = a.Livello == 1 ? p.SettimanePerIlSecondo : p.SettimanePerIlTerzo;
                    if (a.SettimaneAperta(settimana) < servono) return MotivoRifiuto.AttivitaTroppoGiovane;
                    return SpazioPerIngrandire(azione, isolato, a);
                }

                case TipoAzione.ComprareNegozio:
                    if (!p.AttivitaPossibili || !p.NegoziIndipendenti || isolato == null) return MotivoRifiuto.BersaglioNonValido;
                    if (a == null || !a.Indipendente || a.Isolato != isolato.Id || !a.Pronta(settimana)) return MotivoRifiuto.AttivitaNonValida;
                    if (isolato.TenutoDa == Altra(chi)) return MotivoRifiuto.IsolatoDelRivale;
                    return AttivitaDi(isolato, chi) >= p.AttivitaPerIsolato ? MotivoRifiuto.TroppeAttivita : MotivoRifiuto.Nessuno;

                case TipoAzione.VendereAttivita:
                case TipoAzione.DemolireAttivita:
                    if (!p.AttivitaPossibili || isolato == null) return MotivoRifiuto.BersaglioNonValido;
                    return a == null || a.Di != chi || a.Isolato != isolato.Id ? MotivoRifiuto.AttivitaNonValida : MotivoRifiuto.Nessuno;

                case TipoAzione.Assumere:
                case TipoAzione.PrendereCliente:
                {
                    if (!p.LavoraPerTe || !p.AttivitaPossibili || abitante == null) return MotivoRifiuto.BersaglioNonValido;
                    if (a == null || a.Di != chi) return MotivoRifiuto.AttivitaNonValida;
                    int livello = a.LivelloPronto(settimana);
                    bool cliente = azione.Tipo == TipoAzione.PrendereCliente;
                    if (cliente && livello < 3) return MotivoRifiuto.AttivitaNonValida;
                    bool vicino = abitante.Isolato == a.Isolato || cliente && Rete.Confinanti(abitante.Isolato, a.Isolato);
                    if (!vicino) return MotivoRifiuto.AltroIsolato;
                    if (StrappaUnDipendente(azione)) // rivale vivo 2.3
                    {
                        if (abitante.Sostegno(abitante.ImpiegoDi) >= p.SostegnoFedele) return MotivoRifiuto.FedeleAlPadrone;
                    }
                    else if (abitante.Impiego != Impiego.Nessuno || EGestore(abitante)) return MotivoRifiuto.LavoraGia;
                    bool pieno = cliente ? a.Clienti.Count >= p.ClientiPerAttivita : a.Dipendenti.Count >= Posti(a.Ramo, livello);
                    return pieno ? MotivoRifiuto.NessunPosto : MotivoRifiuto.Nessuno;
                }

                case TipoAzione.Licenziare:
                    if (!p.LavoraPerTe || abitante == null) return MotivoRifiuto.BersaglioNonValido;
                    return abitante.Impiego == Impiego.Nessuno || abitante.ImpiegoDi != chi ? MotivoRifiuto.NonLavoraPerTe : MotivoRifiuto.Nessuno;

                case TipoAzione.RisolvereSciopero:
                    if (!p.Scioperi || isolato == null || azione.Quanti < 0 || azione.Quanti > 2) return MotivoRifiuto.BersaglioNonValido;
                    if (a == null || a.Di != chi || a.Isolato != isolato.Id) return MotivoRifiuto.AttivitaNonValida;
                    if (!a.InSciopero) return MotivoRifiuto.NessunoSciopero;
                    return azione.Quanti == 2 && Fazione(chi).UominiNonAssegnati <= 0 ? MotivoRifiuto.UominiInsufficienti : MotivoRifiuto.Nessuno;

                case TipoAzione.Copertura:
                    if (!p.CoperturaPossibile || isolato == null) return MotivoRifiuto.BersaglioNonValido;
                    if (a == null || a.Di != chi || a.Isolato != isolato.Id || !a.Pronta(settimana)) return MotivoRifiuto.AttivitaNonValida;
                    return a.Copertura || IncassaIlPizzo(chi) ? MotivoRifiuto.Nessuno : MotivoRifiuto.SenzaPizzo;

                case TipoAzione.ChiedereUnPrestito:
                {
                    if (!p.PrestitiPossibili || azione.Quanti < 0 || azione.Quanti > 1) return MotivoRifiuto.BersaglioNonValido;
                    Fazione fazione = Fazione(chi);
                    if (fazione.Prestito != null || !RestanoAlmeno(p.SettimaneFinaliSenzaPrestito + 1, Settimana))
                        return MotivoRifiuto.PrestitoNonPossibile;
                    if ((TipoPrestito)azione.Quanti == TipoPrestito.Banca)
                    {
                        if (fazione.BancaChiusa) return MotivoRifiuto.PrestitoNonPossibile;
                        if (IsolatiTenuti(chi) == 0) return MotivoRifiuto.NessunIsolatoTuo;
                    }

                    return MotivoRifiuto.Nessuno;
                }

                default:
                    return MotivoRifiuto.BersaglioNonValido;
            }
        }

        /// <summary>Dove andrebbe il livello dopo: il negozio una casella, l'officina la sua meta', il supermercato tutto.</summary>
        private MotivoRifiuto SpazioPerIngrandire(Azione azione, Isolato isolato, Attivita a)
        {
            int larghezza = LarghezzaLivello(a.Ramo, a.Livello + 1);
            if (a.Livello == 1) return CasellaChiesta(azione.Quanti, isolato, 1);
            bool[] o = OccupateSenza(isolato, a);
            int da = larghezza >= NumeroCaselle ? 0 : a.Casella / larghezza * larghezza;
            for (int c = da; c < da + larghezza; c++)
                if (o[c]) return larghezza > 1 ? MotivoRifiuto.MetaOccupata : MotivoRifiuto.LottoOccupato;
            return MotivoRifiuto.Nessuno;
        }

        /// <summary>
        /// Dove va il negozio o il laboratorio: la casella chiesta, o la prima adatta; il laboratorio, senza casella
        /// chiesta, preferisce una meta' vuota, cosi' potra' diventare officina.
        /// </summary>
        private int CasellaDelSecondo(int quanti, Isolato isolato, Ramo ramo)
        {
            if (quanti <= 0 && ramo == Ramo.Artigianato && Parametri.CaselleEPiccoli)
            {
                int meta = PrimaCasellaPer(isolato, 2);
                if (meta >= 0) return meta;
            }

            return CasellaDi(quanti, isolato, 1);
        }

        /// <summary>Le caselle occupate da tutto tranne l'attivita' data.</summary>
        private bool[] OccupateSenza(Isolato isolato, Attivita senza)
        {
            int casella = senza.Casella, larghezza = senza.Larghezza;
            senza.Casella = -1;
            bool[] o = Occupate(isolato);
            senza.Casella = casella;
            senza.Larghezza = larghezza;
            return o;
        }

        /// <summary>La fazione incassa il pizzo da qualche parte (1f).</summary>
        public bool IncassaIlPizzo(IdFazione chi)
        {
            foreach (Isolato isolato in Quartiere.Isolati)
                if (isolato.PizzoAttivo && isolato.TenutoDa == chi) return true;
            return false;
        }

        private void ApplicaAttivita(Azione azione, EsitoAzione esito)
        {
            ParametriSimulazione p = Parametri;
            IdFazione chi = azione.Chi;
            Fazione fazione = Fazione(chi);
            int settimana = SettimanaInCorso;
            Isolato isolato = IsolatoValido(azione.Bersaglio);
            Abitante abitante = AbitanteValido(azione.Bersaglio);
            Attivita a = azione.Da >= 0 ? AttivitaConId(azione.Da) : null;

            switch (azione.Tipo)
            {
                case TipoAzione.ApriBancarella:
                case TipoAzione.ApriBottega:
                {
                    Ramo ramo = azione.Tipo == TipoAzione.ApriBancarella ? Ramo.Commercio : Ramo.Artigianato;
                    (int costo, _, int settimane) = CostoLivello(ramo, 1);
                    isolato.Aggiungi(new Attivita(_prossimaAttivita++, ramo, chi, isolato.Id, 1, settimana + settimane)
                    {
                        CostoUltimoLivello = costo
                    });
                    break;
                }

                case TipoAzione.IngrandireAttivita:
                {
                    int nuovo = a.Livello + 1;
                    (int costo, _, int settimane) = CostoLivello(a.Ramo, nuovo);
                    int larghezza = LarghezzaLivello(a.Ramo, nuovo);
                    a.Casella = nuovo == 2 ? CasellaDelSecondo(azione.Quanti, isolato, a.Ramo)
                        : larghezza >= NumeroCaselle ? 0
                        : a.Casella / larghezza * larghezza;
                    a.Larghezza = larghezza;
                    a.LivelloPrima = a.Livello;
                    a.Livello = nuovo;
                    a.ProntaDa = settimana + settimane;
                    a.CostoUltimoLivello = costo;
                    SgomberaSotto(isolato);
                    // Fermento 4: un supermercato nuovo con negozi indipendenti li' o accanto: i negozianti protestano.
                    if (nuovo == 3 && a.Ramo == Ramo.Commercio && chi == IdFazione.Giocatore && p.NegoziantiPossibile
                        && NegoziAccanto(isolato.Id).Count > 0)
                        _supermercatoNuovo = a.Id;
                    break;
                }

                case TipoAzione.ComprareNegozio:
                {
                    a.Di = chi;
                    a.CostoUltimoLivello = p.CostoComprareNegozio;
                    Abitante gestore = a.Gestore >= 0 ? Quartiere.Abitanti[a.Gestore] : null;
                    if (gestore != null && gestore.Impiego == Impiego.Nessuno && p.LavoraPerTe) Impiega(gestore, a, Impiego.Dipendente);
                    break;
                }

                case TipoAzione.VendereAttivita:
                    fazione.Denaro += a.CostoUltimoLivello / 2;
                    Chiude(a, macerie: false);
                    break;

                case TipoAzione.DemolireAttivita:
                    foreach (Abitante qui in isolato.Abitanti)
                        Varia(qui, chi, Grandezza.Sostegno, -p.CaloSostegnoDemolire, Causa.Demolire);
                    Chiude(a, macerie: true);
                    break;

                case TipoAzione.Assumere:
                    if (abitante.Impiego != Impiego.Nessuno) PerdeIlPosto(abitante, false); // rivale vivo 2.3: strappato all'altro
                    Impiega(abitante, a, Impiego.Dipendente);
                    if (abitante.Carattere == Carattere.Ambizioso) // fermento 3a
                        AumentaSostegno(abitante, azione.Chi, Parametri.SostegnoAssuntoAmbizioso, Causa.Lavoro);
                    break;
                case TipoAzione.PrendereCliente: Impiega(abitante, a, Impiego.Cliente); break;
                case TipoAzione.Licenziare: PerdeIlPosto(abitante, rancore: abitante.Impiego == Impiego.Dipendente); break;

                case TipoAzione.RisolvereSciopero:
                    FinisceLoSciopero(a);
                    foreach (int id in a.Dipendenti)
                    {
                        Abitante d = Quartiere.Abitanti[id];
                        if (azione.Quanti == 1) Varia(d, chi, Grandezza.Rancore, -p.RancoreAscolto, Causa.Lavoro);
                        if (azione.Quanti == 2)
                        {
                            Varia(d, chi, Grandezza.Paura, p.PauraUomoSciopero, Causa.Lavoro);
                            Varia(d, chi, Grandezza.Rancore, p.RancoreUomoSciopero, Causa.Lavoro);
                        }
                    }

                    if (azione.Quanti == 1) a.AscoltoFinoA = settimana;
                    if (azione.Quanti == 2) AggiungiSospetto(fazione, p.SospettoUomoSciopero);
                    break;

                case TipoAzione.Copertura:
                {
                    bool segna = !a.Copertura;
                    foreach (Attivita altra in TutteLeAttivita())
                        if (altra.Di == chi) altra.Copertura = false;
                    a.Copertura = segna;
                    break;
                }

                case TipoAzione.ChiedereUnPrestito:
                {
                    var tipo = (TipoPrestito)azione.Quanti;
                    bool banca = tipo == TipoPrestito.Banca;
                    fazione.Denaro += p.CreditiPrestito;
                    fazione.Prestito = new Prestito(tipo, chi, banca ? p.RateBanca : p.RateStrozzino,
                        banca ? p.RataBanca : p.RataStrozzino, settimana);
                    break;
                }
            }
        }

        private void Impiega(Abitante abitante, Attivita a, Impiego impiego)
        {
            abitante.Impiego = impiego;
            abitante.ImpiegoDi = a.Di.Value;
            abitante.ImpiegoIn = a.Id;
            abitante.InSciopero = a.InSciopero && impiego == Impiego.Dipendente;
            if (impiego == Impiego.Dipendente) a.Assume(abitante.Id);
            else a.AggiungiCliente(abitante.Id);
        }

        /// <summary>1c: chi perde il posto prende rancore e non conta piu'.</summary>
        private void PerdeIlPosto(Abitante abitante, bool rancore)
        {
            Attivita a = DoveLavora(abitante);
            IdFazione di = abitante.ImpiegoDi;
            if (a != null)
            {
                a.Licenzia(abitante.Id);
                a.TogliCliente(abitante.Id);
            }

            abitante.Lascia();
            if (rancore) Varia(abitante, di, Grandezza.Rancore, Parametri.RancorePostoPerso, Causa.Lavoro);
        }

        /// <summary>L'attivita' chiude: chi ci lavora perde il posto; demolita lascia macerie, venduta o chiusa no.</summary>
        private void Chiude(Attivita a, bool macerie)
        {
            Isolato isolato = Quartiere.Isolati[a.Isolato];
            foreach (int id in new List<int>(a.Dipendenti)) PerdeIlPosto(Quartiere.Abitanti[id], rancore: true);
            foreach (int id in new List<int>(a.Clienti)) PerdeIlPosto(Quartiere.Abitanti[id], rancore: false);
            int casella = a.Casella, larghezza = a.Larghezza;
            isolato.Togli(a);
            if (macerie && casella >= 0) LasciaMacerie(isolato, casella, larghezza);
            if (a.Ramo == Ramo.Artigianato && a.Livello == 3) AggiornaAmbienti();
        }

        private void FinisceLoSciopero(Attivita a)
        {
            a.InSciopero = false;
            a.TreguaFinoA = SettimanaInCorso + Parametri.SettimaneTreguaSciopero;
            foreach (int id in a.Dipendenti) Quartiere.Abitanti[id].InSciopero = false;
        }

        // ------------------------------------------------------------------ scatto

        /// <summary>1b: ambiente in meno dalle officine aperte nell'isolato.</summary>
        public double AmbienteDalleOfficine(Isolato isolato)
        {
            if (!Parametri.AttivitaPossibili) return 0;
            double meno = 0;
            foreach (Attivita a in isolato.Attivita)
                if (a.Ramo == Ramo.Artigianato && a.LivelloPronto(SettimanaInCorso) == 3) meno += Parametri.AmbienteOfficina;
            return meno;
        }

        /// <summary>1e: il fondo del rancore di chi lavora in officina o al supermercato (per la fazione che la tiene).</summary>
        private double FondoRancoreDelLavoro(Abitante abitante, IdFazione fazione)
        {
            if (!Parametri.Scioperi || abitante.Impiego != Impiego.Dipendente || abitante.ImpiegoDi != fazione) return 0;
            Attivita a = DoveLavora(abitante);
            if (a == null || a.LivelloPronto(SettimanaInCorso) < 3) return 0;
            return a.Ramo == Ramo.Artigianato ? Parametri.FondoRancoreOfficina : Parametri.FondoRancoreSupermercato;
        }

        /// <summary>Lo scatto delle attivita', dopo la qualita': negozi che aprono e chiudono, crisi, scioperi, sospetto.</summary>
        private void AttivitaNelloScatto(bool[] pizzoPagato, IdFazione?[] tenuti)
        {
            if (Parametri.NegoziIndipendenti) NegoziCheNasconoEChiudono();
            if (Parametri.SupermercatoSoffoca && Parametri.NegoziIndipendenti) SupermercatoSoffoca();
            int settimana = SettimanaInCorso;
            foreach (Attivita a in new List<Attivita>(TutteLeAttivita()))
            {
                if (a.Di == null) continue;
                IdFazione di = a.Di.Value;
                if (Parametri.Scioperi && a.Pronta(settimana) && InCrisi(a, settimana))
                    foreach (int id in a.Dipendenti)
                        Varia(Quartiere.Abitanti[id], di, Grandezza.Rancore, Parametri.RancoreCrisi, Causa.Lavoro);
                if (Parametri.Scioperi && !a.InSciopero && settimana > a.TreguaFinoA && a.Dipendenti.Count >= Parametri.DipendentiPerSciopero)
                {
                    int arrabbiati = 0;
                    foreach (int id in a.Dipendenti)
                        if (Quartiere.Abitanti[id].Rancore(di) > Quartiere.Abitanti[id].Prudenza) arrabbiati++;
                    if (arrabbiati * 2 > a.Dipendenti.Count)
                    {
                        a.InSciopero = true;
                        foreach (int id in a.Dipendenti) Quartiere.Abitanti[id].InSciopero = true;
                    }
                }
            }

            if (Parametri.CoperturaPossibile)
                foreach (Fazione fazione in _fazioni)
                {
                    // T72: conta chi ha pagato il pizzo in questo scatto, non solo averlo chiesto.
                    bool pagano = false;
                    for (int b = 0; b < pizzoPagato.Length; b++) pagano |= pizzoPagato[b] && tenuti[b] == fazione.Id;
                    foreach (Attivita a in TutteLeAttivita())
                        if (a.Di == fazione.Id && a.Pronta(settimana))
                            AggiungiSospetto(fazione, SospettoDellAttivita(a, fazione.Id, pagano));
                }
        }

        /// <summary>1a: dove la qualita' resta buona apre una bancarella, poi un negozio; dove resta cattiva uno chiude.</summary>
        private void NegoziCheNasconoEChiudono()
        {
            int settimana = SettimanaInCorso;
            foreach (Isolato isolato in Quartiere.Isolati)
            {
                bool buona = isolato.Qualita >= Parametri.QualitaPerAprire && !isolato.PizzoAttivo;
                bool cattiva = isolato.Qualita < Parametri.QualitaPerChiudere;
                isolato.SettimaneQualitaBuona = buona ? isolato.SettimaneQualitaBuona + 1 : 0;
                isolato.SettimaneQualitaCattiva = cattiva ? isolato.SettimaneQualitaCattiva + 1 : 0;

                if (isolato.SettimaneQualitaBuona >= Parametri.SettimaneQualitaBuona)
                {
                    Attivita bancarella = null;
                    foreach (Attivita a in isolato.Attivita)
                        if (a.Indipendente && a.Livello == 1) bancarella = a;
                    if (bancarella == null)
                    {
                        ApreIndipendente(isolato, 1, settimana + 1);
                        _negoziNati++;
                        isolato.SettimaneQualitaBuona = 0;
                    }
                    else if (PrimaCasellaPer(isolato, 1) >= 0)
                    {
                        bancarella.Casella = PrimaCasellaPer(isolato, 1);
                        bancarella.Larghezza = 1;
                        bancarella.LivelloPrima = 1;
                        bancarella.Livello = 2;
                        bancarella.ProntaDa = settimana + 1;
                        SgomberaSotto(isolato);
                        isolato.SettimaneQualitaBuona = 0;
                    }
                }

                if (isolato.SettimaneQualitaCattiva >= Parametri.SettimaneQualitaCattiva)
                {
                    Attivita ultimo = null;
                    foreach (Attivita a in isolato.Attivita)
                        if (a.Indipendente) ultimo = a;
                    if (ultimo != null)
                    {
                        Chiude(ultimo, macerie: false);
                        _negoziChiusi++;
                    }

                    isolato.SettimaneQualitaCattiva = 0;
                }
            }
        }

        /// <summary>1d: gli indipendenti soffocati, con la qualita' bassa per 4 settimane, chiudono.</summary>
        private void SupermercatoSoffoca()
        {
            int settimana = SettimanaInCorso;
            foreach (Isolato isolato in Quartiere.Isolati)
                foreach (Attivita a in new List<Attivita>(isolato.Attivita))
                {
                    if (!a.Indipendente) continue;
                    bool soffoca = Soffocata(a, settimana) && isolato.Qualita < Parametri.QualitaSoffocati;
                    a.SettimaneSoffocata = soffoca ? a.SettimaneSoffocata + 1 : 0;
                    if (a.SettimaneSoffocata < Parametri.SettimaneSoffocati) continue;

                    IdFazione? padrone = PadroneDelSupermercato(isolato.Id, settimana);
                    Chiude(a, macerie: false);
                    _negoziChiusi++;
                    isolato.Coesione = Math.Max(0, isolato.Coesione - Parametri.CoesioneSoffocati);
                    if (padrone != null)
                        foreach (Abitante abitante in isolato.Abitanti)
                            Varia(abitante, padrone.Value, Grandezza.Sostegno, -Parametri.SostegnoSoffocati, Causa.Supermercato);
                }
        }

        private IdFazione? PadroneDelSupermercato(int isolato, int settimana)
        {
            foreach (Isolato vicino in Quartiere.Isolati)
            {
                if (vicino.Id != isolato && !Rete.Confinanti(isolato, vicino.Id)) continue;
                foreach (Attivita s in vicino.Attivita)
                    if (s.Ramo == Ramo.Commercio && s.LivelloPronto(settimana) == 3 && !s.Accordo) return s.Di;
            }

            return null;
        }

        /// <summary>
        /// Le uscite degli affari, dopo il mantenimento: perdite, clienti, rata. Vero se qualcosa non si e' potuto pagare.
        /// Chi non e' pagato smette di essere cliente; la rata saltata resta dovuta.
        /// </summary>
        private bool PagaGliAffari(Fazione fazione, List<VoceAffari> conto)
        {
            bool nonPagato = false;
            foreach (VoceAffari v in conto)
            {
                if (!v.Uscita) continue;
                int dovuto = -v.Crediti;
                switch (v.Tipo)
                {
                    case TipoVoceAffari.Perdita:
                        if (fazione.Denaro < dovuto) nonPagato = true;
                        fazione.Spende(VoceSpesa.Attivita, Math.Min(fazione.Denaro, dovuto)); // rivale vivo 6
                        fazione.Denaro = Math.Max(0, fazione.Denaro - dovuto);
                        break;

                    case TipoVoceAffari.Clienti:
                    {
                        Attivita a = AttivitaConId(v.Attivita);
                        if (a == null) break;
                        foreach (int id in new List<int>(a.Clienti))
                        {
                            if (fazione.Denaro >= Parametri.CreditiCliente)
                            {
                                fazione.Denaro -= Parametri.CreditiCliente;
                                fazione.Spende(VoceSpesa.Attivita, Parametri.CreditiCliente); // rivale vivo 6
                                continue;
                            }

                            nonPagato = true;
                            PerdeIlPosto(Quartiere.Abitanti[id], rancore: false);
                        }

                        break;
                    }

                    case TipoVoceAffari.Rata:
                        nonPagato |= !PagaLaRata(fazione);
                        break;

                    case TipoVoceAffari.Collaboratore:
                        nonPagato |= !PagaIlCollaboratore(fazione, v);
                        break;

                    case TipoVoceAffari.Incarico: // T61: senza crediti non parla, ma il conto non resta aperto
                        PagaLIncarico(fazione, v);
                        break;

                    case TipoVoceAffari.Fornitore: // T64
                    case TipoVoceAffari.DebitoFornitore:
                        PagaIlFornitore(fazione, v);
                        break;
                }
            }

            return nonPagato;
        }

        /// <summary>1g: la rata; saltata: la banca dopo due si prende l'ultima attivita', lo strozzino minaccia.</summary>
        private bool PagaLaRata(Fazione fazione)
        {
            Prestito prestito = fazione.Prestito;
            if (prestito == null) return true;
            bool strozzinoDellaBanda = prestito.Tipo == TipoPrestito.Strozzino && fazione.Id == IdFazione.Giocatore
                                       && Rivale == TipoRivale.BandaDelMercato && Fazione(IdFazione.Rivale).InScena;
            if (fazione.Denaro >= prestito.Rata)
            {
                fazione.Denaro -= prestito.Rata;
                fazione.Spende(VoceSpesa.Altro, prestito.Rata); // rivale vivo 6
                if (strozzinoDellaBanda) Fazione(IdFazione.Rivale).Denaro += prestito.Rata;
                prestito.RateRestanti--;
                if (prestito.RateRestanti <= 0) fazione.Prestito = null;
                return true;
            }

            prestito.RateSaltate++;
            if (prestito.Tipo == TipoPrestito.Banca)
            {
                if (prestito.RateSaltate < Parametri.RateSaltateBanca) return false;
                Attivita ultima = null;
                foreach (Attivita a in TutteLeAttivita())
                    if (a.Di == fazione.Id && (ultima == null || a.Id > ultima.Id)) ultima = a;
                if (ultima != null)
                {
                    Chiude(ultima, macerie: false);
                }
                else
                {
                    foreach (Isolato isolato in Quartiere.Isolati)
                        if (isolato.TenutoDa == fazione.Id)
                            foreach (Abitante abitante in isolato.Abitanti)
                                Varia(abitante, fazione.Id, Grandezza.Sostegno, -Parametri.CaloSostegnoBanca, Causa.Prestito);
                    fazione.BancaChiusa = true;
                }

                fazione.Prestito = null;
                return false;
            }

            prestito.Rata += Parametri.RincaroRataStrozzino;
            Isolato casa = Quartiere.Isolati[fazione.IsolatoDiPartenza];
            foreach (Abitante abitante in casa.Abitanti)
            {
                Varia(abitante, fazione.Id, Grandezza.Sostegno, -Parametri.CaloSostegnoStrozzino, Causa.Prestito);
                if (strozzinoDellaBanda) Varia(abitante, IdFazione.Rivale, Grandezza.Paura, Parametri.PauraStrozzino, Causa.Prestito);
            }

            return false;
        }

        /// <summary>1e: le settimane di fila senza pagare, se la fazione ha attivita' o un prestito.</summary>
        private void ContaLaBancarotta(Fazione fazione, bool nonPagato)
        {
            if (!Parametri.Bancarotta) return;
            bool esposta = HaAttivita(fazione.Id) || fazione.Prestito != null;
            fazione.SettimaneSenzaPagare = esposta && nonPagato ? fazione.SettimaneSenzaPagare + 1 : 0;
        }

        /// <summary>1f: una retata o una denuncia contro la fazione chiude la sua copertura per 4 settimane.</summary>
        private void ChiudiLaCopertura(IdFazione chi)
        {
            if (!Parametri.CoperturaPossibile) return;
            foreach (Attivita a in TutteLeAttivita())
                if (a.Di == chi && a.Copertura) a.ChiusaFinoA = SettimanaInCorso + Parametri.SettimaneCoperturaChiusa - 1;
        }

        private void CopiaIlFermento(Partita o, IRng dado)
        {
            _rngNegozi = dado;
            _prossimaAttivita = o._prossimaAttivita;
            _negoziNati = o._negoziNati;
            _negoziChiusi = o._negoziChiusi;
        }
    }
}
