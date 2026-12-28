using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>
    /// Un rivale vivo, parte 2 (docs/PASSO_RIVALE_VIVO.md): sabotare, rinforzi, strappare un dipendente, il sindacato per
    /// tutti e riparare dove si tiene. Valgono per te e per il rivale, con gli stessi costi. Tutto [inventata per il gioco].
    /// </summary>
    public sealed partial class Partita
    {
        /// <summary>2.2: i rinforzi di ogni fazione ancora qui: quanti uomini e fino a quale settimana.</summary>
        private readonly List<(IdFazione Chi, int Quanti, int FinoA)> _rinforzi = new List<(IdFazione, int, int)>();

        private void CopiaLeMosseNuove(Partita o) => _rinforzi.AddRange(o._rinforzi);

        internal static bool AzioneDelleMosseNuove(TipoAzione tipo) =>
            tipo == TipoAzione.Sabotare || tipo == TipoAzione.Rinforzi || tipo == TipoAzione.Ascoltare;

        private (int Tempo, int Denaro) CostoMosseNuove(Azione azione)
        {
            ParametriSimulazione p = Parametri;
            switch (azione.Tipo)
            {
                case TipoAzione.Sabotare: return (p.TempoSabotare, 0);
                case TipoAzione.Ascoltare: return (p.TempoAscoltare, p.CostoAscoltare); // parte 3
                default: return (p.TempoRinforzi, p.CostoRinforzi);
            }
        }

        private MotivoRifiuto RequisitiMosseNuove(Azione azione)
        {
            ParametriSimulazione p = Parametri;
            IdFazione chi = azione.Chi;
            int settimana = SettimanaInCorso;
            if (azione.Tipo == TipoAzione.Ascoltare) return RequisitiAscoltare(azione); // parte 3
            if (azione.Tipo == TipoAzione.Rinforzi)
            {
                if (!p.Rinforzi) return MotivoRifiuto.BersaglioNonValido;
                if (!HaAvutoUomini(chi)) return MotivoRifiuto.MaiAvutoUomini;
                return settimana < ProssimiRinforzi(chi) ? MotivoRifiuto.TroppoPresto : MotivoRifiuto.Nessuno;
            }

            if (!p.Sabotare) return MotivoRifiuto.BersaglioNonValido;
            Isolato isolato = IsolatoValido(azione.Bersaglio);
            if (isolato == null) return MotivoRifiuto.BersaglioNonValido;
            if (!DaSabotare(azione, isolato)) return MotivoRifiuto.NienteDaSabotare;
            if (isolato.Uomini(chi) == 0) return MotivoRifiuto.NessunUomoNellIsolato;
            if (isolato.Uomini(chi) < p.UominiSabotare) return MotivoRifiuto.UominiInsufficienti;
            if (isolato.DifesoDa(Altra(chi), settimana)) return MotivoRifiuto.IsolatoDifeso;
            return settimana < ProssimoSabotaggio(chi) ? MotivoRifiuto.TroppoPresto : MotivoRifiuto.Nessuno;
        }

        /// <summary>2.1: il bersaglio e' un edificio o un'attivita' dell'altro, pronto e non gia' fuori uso.</summary>
        private bool DaSabotare(Azione azione, Isolato isolato)
        {
            IdFazione altra = Altra(azione.Chi);
            int settimana = SettimanaInCorso;
            if (azione.Da >= 0)
            {
                Attivita a = AttivitaConId(azione.Da);
                return a != null && a.Isolato == isolato.Id && a.Di == altra && a.Pronta(settimana) && !a.DaRiparare;
            }

            if (azione.Quanti < 0 || azione.Quanti > (int)UltimoEdificio) return false;
            Edificio e = isolato.Edificio((TipoEdificio)azione.Quanti);
            return e != null && e.Di == altra && e.Pronto(settimana) && !e.DaRiparare;
        }

        private bool ApplicaMosseNuove(Azione azione)
        {
            if (!AzioneDelleMosseNuove(azione.Tipo)) return false;
            ParametriSimulazione p = Parametri;
            IdFazione chi = azione.Chi;
            Fazione fazione = Fazione(chi);
            if (azione.Tipo == TipoAzione.Ascoltare) // parte 3
            {
                Ascolta(AbitanteValido(azione.Bersaglio));
                return true;
            }

            if (azione.Tipo == TipoAzione.Rinforzi)
            {
                fazione.UominiNonAssegnati += p.UominiRinforzi;
                _rinforzi.Add((chi, p.UominiRinforzi, SettimanaInCorso + p.SettimaneRinforzi - 1));
                AggiungiSospetto(fazione, p.SospettoRinforzi);
                return true;
            }

            Isolato isolato = IsolatoValido(azione.Bersaglio);
            if (azione.Da >= 0) AttivitaConId(azione.Da).Sabotata = true;
            else isolato.Edificio((TipoEdificio)azione.Quanti).Sabotato = true;
            AggiungiSospetto(fazione, PoliziaPulitaVicino(isolato, chi) ? p.SospettoSabotareConPolizia : p.SospettoSabotare);
            foreach (Abitante a in isolato.Abitanti) Varia(a, chi, Grandezza.Paura, p.PauraSabotare, Causa.Sabotaggio);
            return true;
        }

        /// <summary>2.1: un posto di polizia aperto e non corrotto da chi sabota, nell'isolato o accanto.</summary>
        public bool PoliziaPulitaVicino(Isolato isolato, IdFazione chi)
        {
            if (!Parametri.PoliziaPossibile || PoliziaCorrottaDa == chi) return false;
            foreach (Isolato b in Quartiere.Isolati)
                if ((b.Id == isolato.Id || Rete.Confinanti(b.Id, isolato.Id)) && Aperto(b, TipoEdificio.Polizia)) return true;
            return false;
        }

        /// <summary>2.1: da quale settimana chi puo' sabotare di nuovo (una volta ogni 6 settimane).</summary>
        public int ProssimoSabotaggio(IdFazione chi) => UltimaFatta(chi, TipoAzione.Sabotare) is int s ? s + Parametri.SettimaneTraSabotaggi : 0;

        /// <summary>2.2: da quale settimana chi puo' chiamare di nuovo i rinforzi (una volta ogni 8 settimane).</summary>
        public int ProssimiRinforzi(IdFazione chi) => UltimaFatta(chi, TipoAzione.Rinforzi) is int s ? s + Parametri.SettimaneTraRinforzi : 0;

        private int? UltimaFatta(IdFazione chi, TipoAzione tipo)
        {
            for (int i = _azioni.Count - 1; i >= 0; i--)
                if (_azioni[i].Fatta && _azioni[i].Azione.Chi == chi && _azioni[i].Azione.Tipo == tipo) return _azioni[i].Settimana;
            return null;
        }

        /// <summary>2.2: gli uomini dei rinforzi ancora qui (oltre il limite di V138).</summary>
        public int UominiDeiRinforzi(IdFazione chi)
        {
            int quanti = 0;
            foreach ((IdFazione di, int n, _) in _rinforzi)
                if (di == chi) quanti += n;
            return quanti;
        }

        /// <summary>2.2: fino a quale settimana restano i rinforzi di chi (0 se non ne ha).</summary>
        public int RinforziFinoA(IdFazione chi)
        {
            int fino = 0;
            foreach ((IdFazione di, _, int f) in _rinforzi)
                if (di == chi) fino = Math.Max(fino, f);
            return fino;
        }

        /// <summary>
        /// 2.2, nello scatto prima degli stipendi: allo scatto della loro ultima settimana i rinforzi se ne vanno (prima i
        /// liberi, poi dall'isolato con piu' uomini). Gli stipendi li pagano gli scatti delle settimane prima.
        /// </summary>
        private void RinforziCheSeNeVanno()
        {
            for (int i = _rinforzi.Count - 1; i >= 0; i--)
            {
                (IdFazione chi, int quanti, int finoA) = _rinforzi[i];
                if (SettimanaInCorso < finoA) continue; // restano le settimane da quella in cui arrivano a finoA comprese
                _rinforzi.RemoveAt(i);
                Fazione fazione = Fazione(chi);
                int andati = 0;
                while (andati < quanti && PerdeUnUomo(fazione)) andati++;
                if (andati > 0) _fattiSituazioni.Add(new FattoSituazione(SettimanaInCorso, TipoFattoSituazione.RinforziSeNeVanno, chi, Quanti: andati));
            }
        }

        /// <summary>
        /// 2.3: Assumere una persona che lavora per l'altro come dipendente: costa 20 crediti in piu'. Vero solo con la regola.
        /// </summary>
        internal bool StrappaUnDipendente(Azione azione)
        {
            if (!Parametri.StrappareDipendenti || azione.Tipo != TipoAzione.Assumere) return false;
            Abitante abitante = AbitanteValido(azione.Bersaglio);
            return abitante != null && abitante.Impiego == Impiego.Dipendente && abitante.ImpiegoDi == Altra(azione.Chi) && !EGestore(abitante);
        }
    }
}
