using System;
using System.Collections.Generic;

namespace Taito.Simulazione
{
    /// <summary>
    /// Una voce sul rivale (§4.1, V49): annunciata in <see cref="Settimana"/>, il rivale si allarga
    /// sull'isolato da <see cref="DallaSettimana"/>. La frase la costruisce la grafica.
    /// </summary>
    public sealed record Voce(IdFazione Fazione, int Isolato, int Settimana, int DallaSettimana);

    /// <summary>Chi decide le mosse del rivale. Agisce solo con PuoFare ed Esegui, come il giocatore.</summary>
    internal interface IComportamentoRivale
    {
        void Agisci(Partita partita);
    }

    /// <summary>
    /// Le priorita' del §4.2 (banda del mercato) e del §4.3 (attivista rivale), con V49-V59,
    /// e la reazione ai tuoi 5 isolati (§5.1, V64, V65).
    /// Legge solo lo stato pubblico della partita e non usa il caso: a parita' sceglie l'id piu' basso.
    /// </summary>
    internal sealed class ComportamentoRivale : IComportamentoRivale
    {
        private const IdFazione Lui = IdFazione.Rivale;
        private const IdFazione Tu = IdFazione.Giocatore;

        private readonly List<int> _puniti = new List<int>();
        private readonly List<int> _risposteInSospeso = new List<int>();
        private bool[] _tuoiAlloScorso;
        private int? _annunciato;
        private int _settimanaAnnuncio;
        private int? _reazione;

        private Partita _p;
        private int _settimana;

        /// <summary>V51: fino a questa settimana niente B3 ne' B5.</summary>
        internal int NascostaFinoA { get; private set; }

        public void Agisci(Partita partita)
        {
            _p = partita;
            _settimana = partita.SettimanaInCorso;

            var tuoiOra = new bool[_p.Quartiere.Isolati.Count];
            var presiDaTe = new List<int>();
            foreach (Isolato isolato in _p.Quartiere.Isolati)
            {
                tuoiOra[isolato.Id] = isolato.TenutoDa == Tu;
                bool primaNo = _tuoiAlloScorso == null || !_tuoiAlloScorso[isolato.Id];
                if (tuoiOra[isolato.Id] && primaNo && ConfinaConUnoMio(isolato.Id)) presiDaTe.Add(isolato.Id);
            }

            if (_p.Rivale == TipoRivale.BandaDelMercato) Banda(presiDaTe);
            else Attivista(presiDaTe);

            _tuoiAlloScorso = tuoiOra;
        }

        private Fazione Io => _p.Fazione(Lui);

        private ParametriSimulazione Par => _p.Parametri;

        private bool Arrestato => Io.ArrestatoFinoA >= _settimana;

        private bool Nascosta => NascostaFinoA >= _settimana;

        // --- Banda del mercato (§4.2) ---

        private void Banda(List<int> presiDaTe)
        {
            var calmi = new List<int>();
            if (!Arrestato) SiNasconde();
            if (!Arrestato) SpegneLeRivolte(calmi);
            if (!Arrestato) RispondeBanda(presiDaTe, calmi);
            if (!Arrestato && !ReagisceBanda()) SiAllargaBanda();
            IncassaECresce();
        }

        /// <summary>Priorita' 1, V51.</summary>
        private void SiNasconde()
        {
            if (Io.Sospetto >= Par.SogliaNascondersi) NascostaFinoA = _settimana + Par.SettimaneNascosta - 1;
            while (Io.Sospetto >= Par.SogliaNascondersi && Prova(Azione.ComprareIlSilenzio(Lui))) { }
        }

        /// <summary>Priorita' 2: favori a chi e' piu' vicino alla soglia, finche' l'isolato non torna sotto la quota.</summary>
        private void SpegneLeRivolte(List<int> calmi)
        {
            foreach (Isolato isolato in _p.Quartiere.Isolati)
            {
                if (isolato.TenutoDa != Lui || !VicinoAllaRivolta(isolato)) continue;
                calmi.Add(isolato.Id);
                while (VicinoAllaRivolta(isolato))
                {
                    Abitante piuVicino = null;
                    foreach (Abitante abitante in isolato.Abitanti)
                        if (VicinoAllaSoglia(abitante) && (piuVicino == null || Distanza(abitante) < Distanza(piuVicino)))
                            piuVicino = abitante;
                    if (!Prova(Azione.FareUnFavore(Lui, piuVicino.Id))) break;
                }

                // Quartiere vivo: dopo i favori, il parco pagato dove sta spegnendo una rivolta, se non c'e' e se ha i crediti.
                if (ParcoPerIlRivale && !CantiereAperto() && isolato.Parco(_settimana) == StatoParco.Nessuno)
                    Prova(Azione.ParcoAPagamento(Lui, isolato.Id));
            }
        }

        private bool ParcoPerIlRivale => Par.ParcoPossibile && Par.ParcoDelRivale;

        /// <summary>Quartiere vivo: un cantiere alla volta (parte 3: anche gli edifici e l'ingrandimento in clinica).</summary>
        private bool CantiereAperto()
        {
            foreach (Isolato isolato in _p.Quartiere.Isolati)
            {
                if (isolato.ParcoDi == Lui && isolato.Parco(_settimana) == StatoParco.Cantiere) return true;
                foreach (Edificio e in isolato.Edifici)
                    if ((e.Di == Lui && !e.Pronto(_settimana)) || (e.ClinicaDi == Lui && e.ClinicaInCantiere(_settimana))) return true;
            }

            return false;
        }

        private double Distanza(Abitante abitante) => abitante.Prudenza - abitante.Rancore(Lui);

        private bool VicinoAllaSoglia(Abitante abitante) =>
            abitante.Rancore(Lui) > 0 && Distanza(abitante) <= Par.MargineRivolta;

        private bool VicinoAllaRivolta(Isolato isolato)
        {
            int vicini = 0;
            foreach (Abitante abitante in isolato.Abitanti)
                if (VicinoAllaSoglia(abitante)) vicini++;
            return vicini * 100 >= Par.PercentualeVicinoAllaRivolta * isolato.Abitanti.Count;
        }

        /// <summary>Priorita' 3, V53: testimone esposto, partecipanti, assemblee e difese vicine, isolati presi da te.</summary>
        private void RispondeBanda(List<int> presiDaTe, List<int> calmi)
        {
            foreach (int testimone in Io.TestimoniScoperti)
            {
                if (_puniti.Contains(testimone)) continue;
                Abitante abitante = _p.Quartiere.Abitanti[testimone];
                if (!PuoColpire(abitante.Isolato, calmi)) continue;
                if (!Punisce(abitante)) continue;
                _puniti.Add(testimone);
                break;
            }

            foreach (Assemblea assemblea in new List<Assemblea>(_p.Assemblee))
            {
                if (assemblea.Fazione != Tu || assemblea.Settimana != _settimana - 1) continue;
                if (_p.Quartiere.Isolati[assemblea.Isolato].Uomini(Lui) == 0 || !PuoColpire(assemblea.Isolato, calmi)) continue;

                var partecipanti = new List<Abitante>();
                foreach (int id in assemblea.Partecipanti) partecipanti.Add(_p.Quartiere.Abitanti[id]);
                partecipanti.Sort(PerSostegnoVersoDiTe);
                for (int i = 0; i < partecipanti.Count && i < Par.PartecipantiDaIntimidire; i++)
                    Prova(Azione.Intimidire(Lui, partecipanti[i].Id));
            }

            // Le azioni della settimana passata, raccolte prima: Esegui allunga il registro.
            var vicine = new List<int>();
            foreach (AzioneFatta fatta in _p.Azioni)
            {
                if (fatta.Azione.Chi != Tu || !fatta.Fatta || fatta.Settimana != _settimana - 1) continue;
                if (fatta.Azione.Tipo != TipoAzione.Assemblea && fatta.Azione.Tipo != TipoAzione.OrganizzareLaDifesa) continue;
                if (!vicine.Contains(fatta.Azione.Bersaglio)) vicine.Add(fatta.Azione.Bersaglio);
            }

            foreach (int id in vicine)
            {
                Isolato isolato = _p.Quartiere.Isolati[id];
                if (isolato.TenutoDa == Lui || !ConfinaConUnoMio(id) || !PuoColpire(id, calmi)) continue;
                Abitante bersaglio = ChiTiSegueDiPiu(isolato);
                if (bersaglio != null && Io.Tempo >= Par.TempoAzione && Porta(isolato, 1))
                    Prova(Azione.Intimidire(Lui, bersaglio.Id));
            }

            foreach (int id in presiDaTe)
            {
                Abitante bersaglio = ChiTiSegueDiPiu(_p.Quartiere.Isolati[id]);
                if (bersaglio != null && PuoColpire(id, calmi)) Punisce(bersaglio);
            }
        }

        /// <summary>B3 e B5 non si fanno se nascosta, dove spegne una rivolta o dove hai organizzato la difesa.</summary>
        private bool PuoColpire(int isolato, List<int> calmi) =>
            !Nascosta && !calmi.Contains(isolato) && !_p.Quartiere.Isolati[isolato].DifesoDa(Tu, _settimana);

        private bool Punisce(Abitante bersaglio)
        {
            Isolato isolato = _p.Quartiere.Isolati[bersaglio.Isolato];
            if (Io.Tempo < Par.TempoPunizione || !Porta(isolato, Par.UominiPunizione)) return false;
            return Prova(Azione.PunizioneEsemplare(Lui, bersaglio.Id));
        }

        /// <summary>Priorita' 4, V54: un uomo dove tiene, gli altri sull'isolato annunciato, al massimo 3 B3.</summary>
        private void SiAllargaBanda()
        {
            Isolato bersaglio = Bersaglio(coesioneAlta: false);
            if (bersaglio != null) Ammassa(bersaglio, Par.IntimidazioniPerAllargarsi);
            else UnUomoDoveTiene();
        }

        /// <summary>
        /// V64, §5.1: durante il conto alla rovescia, al posto della priorita' 4. Annuncia il tuo isolato piu' debole
        /// con una voce; dalla settimana dopo ci porta tutti gli uomini liberi e ci fa B3 senza il limite di 3.
        /// </summary>
        private bool ReagisceBanda()
        {
            if (!Reazione(out Isolato debole, out bool appenaAnnunciato)) return false;
            if (appenaAnnunciato) UnUomoDoveTiene();
            else Ammassa(debole, int.MaxValue);
            return true;
        }

        /// <summary>Un uomo dove tiene, tutti gli altri su "verso"; poi B3 a chi non sta con lui, dal piu' prudente.</summary>
        private void Ammassa(Isolato verso, int massimoB3)
        {
            UnUomoDoveTiene();
            if (Io.UominiNonAssegnati > 0)
                Prova(Azione.Presidiare(Lui, Azione.NonAssegnati, verso.Id, Io.UominiNonAssegnati));
            foreach (Isolato isolato in _p.Quartiere.Isolati)
                if (isolato.TenutoDa == Lui && isolato.Uomini(Lui) > 1 && !verso.RitiratoDa(Lui, _settimana))
                    Prova(Azione.Presidiare(Lui, isolato.Id, verso.Id, isolato.Uomini(Lui) - 1));

            if (Nascosta || verso.Uomini(Lui) == 0 || verso.DifesoDa(Tu, _settimana)) return;
            var daPiegare = new List<Abitante>();
            foreach (Abitante abitante in verso.Abitanti)
                if (!_p.PosizioneDi(abitante).StaCon(Lui)) daPiegare.Add(abitante);
            daPiegare.Sort((a, b) => a.Prudenza != b.Prudenza ? b.Prudenza.CompareTo(a.Prudenza) : a.Id.CompareTo(b.Id));

            int fatte = 0;
            foreach (Abitante abitante in daPiegare)
            {
                if (fatte == massimoB3 || verso.Uomini(Lui) == 0 || Io.Tempo < Par.TempoAzione) break;
                if (Prova(Azione.Intimidire(Lui, abitante.Id))) fatte++;
            }
        }

        private void UnUomoDoveTiene()
        {
            foreach (Isolato isolato in _p.Quartiere.Isolati)
                if (isolato.TenutoDa == Lui && isolato.Uomini(Lui) == 0)
                    Porta(isolato, 1);
        }

        /// <summary>Priorita' 5, V55, V63: pizzo dove tiene, un uomo se ha piu' crediti della soglia della difficolta'.</summary>
        private void IncassaECresce()
        {
            foreach (Isolato isolato in _p.Quartiere.Isolati)
                if (isolato.TenutoDa == Lui && !isolato.PizzoAttivo)
                    Prova(Azione.ChiedereIlPizzo(Lui, isolato.Id));
            if (Io.Denaro > CreditiPerReclutare) Prova(Azione.Reclutare(Lui));
        }

        private int CreditiPerReclutare =>
            _p.Impostazioni.TempoRivale < 10 ? Par.CreditiPerReclutareFacile
            : _p.Impostazioni.TempoRivale > 10 ? Par.CreditiPerReclutareDifficile
            : Par.CreditiPerReclutare;

        /// <summary>
        /// Porta uomini fino a "quanti": prima i non assegnati, poi dall'isolato con piu' uomini,
        /// lasciandone uno dove tiene. Falso se non ci riesce o perde lo scontro.
        /// </summary>
        private bool Porta(Isolato verso, int quanti)
        {
            while (verso.Uomini(Lui) < quanti)
            {
                int mancano = quanti - verso.Uomini(Lui);
                if (Io.UominiNonAssegnati > 0)
                {
                    if (!Prova(Azione.Presidiare(Lui, Azione.NonAssegnati, verso.Id, Math.Min(mancano, Io.UominiNonAssegnati))))
                        return false;
                    continue;
                }

                Isolato da = null;
                foreach (Isolato isolato in _p.Quartiere.Isolati)
                    if (isolato != verso && Disponibili(isolato) > 0 && (da == null || Disponibili(isolato) > Disponibili(da)))
                        da = isolato;
                if (da == null) return false;
                if (!Prova(Azione.Presidiare(Lui, da.Id, verso.Id, Math.Min(mancano, Disponibili(da))))) return false;
            }

            return true;
        }

        private int Disponibili(Isolato isolato) => isolato.Uomini(Lui) - (isolato.TenutoDa == Lui ? 1 : 0);

        // --- Attivista rivale (§4.3) ---

        private void Attivista(List<int> presiDaTe)
        {
            if (!Arrestato) SiDifende();
            if (!Arrestato) TiDenuncia();
            if (!Arrestato) ReagisceAttivista();
            if (!Arrestato) RispondeAttivista(presiDaTe);
            if (!Arrestato) FaIlParco();
            if (!Arrestato) Costruisce();
            if (!Arrestato) SiAllargaAttivista();
            Cresce();
        }

        /// <summary>Priorita' 1, V56.</summary>
        private void SiDifende()
        {
            foreach (Isolato isolato in _p.Quartiere.Isolati)
                if (isolato.TenutoDa == Lui && isolato.Uomini(Tu) > 0 && !isolato.DifesoDa(Lui, _settimana))
                    Prova(Azione.OrganizzareLaDifesa(Lui, isolato.Id));
        }

        /// <summary>Priorita' 2, V57.</summary>
        private void TiDenuncia()
        {
            if (_p.Fazione(Tu).Sospetto < Par.SogliaDenunciaRivale) return;
            Abitante testimone = null;
            foreach (Abitante abitante in _p.Quartiere.Abitanti)
                if (_p.PosizioneDi(abitante).Segue(Lui) && abitante.Paura(Tu) < Par.SogliaPauraTestimone
                    && (testimone == null || abitante.Sostegno(Lui) > testimone.Sostegno(Lui)))
                    testimone = abitante;
            if (testimone != null) Prova(Azione.Denunciare(Lui, testimone.Id));
        }

        /// <summary>
        /// V65, §5.1: durante il conto alla rovescia, ogni settimana, la priorita' 3 nel tuo isolato piu' debole,
        /// prima delle altre risposte. Se non si puo' fare (per esempio c'e' gia' stato un evento) non resta in sospeso.
        /// </summary>
        private void ReagisceAttivista()
        {
            if (!Reazione(out Isolato debole, out _)) return;
            Prova(Azione.Assemblea(Lui, debole.Id));
        }

        /// <summary>Priorita' 3 e V60: assemblea nell'isolato che hai preso; slitta se c'e' gia' stato un evento.</summary>
        private void RispondeAttivista(List<int> presiDaTe)
        {
            foreach (int id in presiDaTe)
                if (!_risposteInSospeso.Contains(id)) _risposteInSospeso.Add(id);
            _risposteInSospeso.Sort();

            foreach (int id in _risposteInSospeso.ToArray())
            {
                if (_p.Quartiere.Isolati[id].TenutoDa != Tu)
                {
                    _risposteInSospeso.Remove(id);
                    continue;
                }

                MotivoRifiuto motivo = _p.PuoFare(Azione.Assemblea(Lui, id));
                if (motivo == MotivoRifiuto.Nessuno) _p.Esegui(Azione.Assemblea(Lui, id));
                if (motivo != MotivoRifiuto.EventoGiaQuestaSettimana && motivo != MotivoRifiuto.TempoInsufficiente)
                    _risposteInSospeso.Remove(id);
            }
        }

        /// <summary>
        /// Quartiere vivo, prima di allargarsi: il parco con i vicini in un suo isolato senza parco, dalla qualita' piu' bassa
        /// (a pari qualita' l'id piu' basso), se ha i crediti della soglia e nessun cantiere aperto.
        /// </summary>
        private void FaIlParco()
        {
            if (!ParcoPerIlRivale || CantiereAperto() || Io.Denaro < Par.CreditiParcoAttivistaRivale) return;
            var senzaParco = new List<Isolato>();
            foreach (Isolato isolato in _p.Quartiere.Isolati)
                if (isolato.TenutoDa == Lui && isolato.Parco(_settimana) == StatoParco.Nessuno) senzaParco.Add(isolato);
            senzaParco.Sort((a, b) => a.Qualita != b.Qualita ? a.Qualita.CompareTo(b.Qualita) : a.Id.CompareTo(b.Id));
            foreach (Isolato isolato in senzaParco)
                if (Prova(Azione.ParcoConIVicini(Lui, isolato.Id))) return;
        }

        /// <summary>
        /// Parte 3, dopo il parco: prima la richiesta dei suoi abitanti, se ha i crediti; poi, un cantiere alla volta e solo se
        /// dopo aver pagato gli restano <see cref="ParametriSimulazione.CreditiRestantiEdificioRivale"/> crediti:
        /// l'ambulatorio nel suo isolato con la salute piu' bassa, il posto di polizia dove la tua paura media e' almeno
        /// <see cref="ParametriSimulazione.PauraPoliziaRivale"/>, la clinica (salute piu' bassa), la scuola (coesione piu'
        /// bassa). Con i vicini; a parita' l'id piu' basso. La quota resta sempre normale.
        /// </summary>
        private void Costruisce()
        {
            Richiesta richiesta = _p.RichiestaAperta(Lui);
            if (richiesta != null) Esaudisce(richiesta);
            if (!Par.Costruire || CantiereAperto()) return;

            var miei = new List<Isolato>();
            foreach (Isolato isolato in _p.Quartiere.Isolati)
                if (isolato.TenutoDa == Lui) miei.Add(isolato);

            miei.Sort((a, b) => a.Salute != b.Salute ? a.Salute.CompareTo(b.Salute) : a.Id.CompareTo(b.Id));
            if (ProvaACostruire(TipoAzione.AmbulatorioConIVicini, miei)) return;

            var paura = new List<Isolato>();
            foreach (Isolato isolato in miei)
                if (_p.PauraMedia(isolato, Tu) >= Par.PauraPoliziaRivale) paura.Add(isolato);
            paura.Sort((a, b) =>
            {
                double pa = _p.PauraMedia(a, Tu), pb = _p.PauraMedia(b, Tu);
                return pa != pb ? pb.CompareTo(pa) : a.Id.CompareTo(b.Id);
            });
            if (ProvaACostruire(TipoAzione.PostoDiPolizia, paura)) return;

            if (ProvaACostruire(TipoAzione.ClinicaConIVicini, miei)) return;

            miei.Sort((a, b) => a.Coesione != b.Coesione ? a.Coesione.CompareTo(b.Coesione) : a.Id.CompareTo(b.Id));
            ProvaACostruire(TipoAzione.ScuolaConIVicini, miei);
        }

        private bool ProvaACostruire(TipoAzione tipo, List<Isolato> dove)
        {
            bool intero = Io.Denaro - _p.CostoDi(tipo).Denaro >= Par.CreditiRestantiEdificioRivale;
            // Fermento 1.0: se l'intero non se lo puo' permettere, il piccolo.
            bool piccolo = !intero && Par.CaselleEPiccoli && Partita.HaVersionePiccola(Partita.EdificioDi(tipo))
                           && Io.Denaro - _p.CostoDi(Azione.Costruisci(Lui, tipo, 0, piccolo: true)).Denaro
                           >= Par.CreditiRestantiEdificioRivale;
            if (!intero && !piccolo) return false;
            foreach (Isolato isolato in dove)
                if (Prova(Azione.Costruisci(Lui, tipo, isolato.Id, piccolo: piccolo))) return true;
            return false;
        }

        /// <summary>La richiesta dei suoi abitanti: con i vicini se puo', altrimenti a pagamento.</summary>
        private void Esaudisce(Richiesta richiesta)
        {
            int isolato = richiesta.Isolato;
            switch (richiesta.Voce)
            {
                case VoceRichiesta.Ambulatorio:
                    if (!Prova(Azione.Costruisci(Lui, TipoAzione.AmbulatorioConIVicini, isolato)))
                        Prova(Azione.Costruisci(Lui, TipoAzione.AmbulatorioAPagamento, isolato));
                    break;
                case VoceRichiesta.Clinica:
                    if (!Prova(Azione.Costruisci(Lui, TipoAzione.ClinicaConIVicini, isolato)))
                        Prova(Azione.Costruisci(Lui, TipoAzione.ClinicaAPagamento, isolato));
                    break;
                case VoceRichiesta.Scuola:
                    if (!Prova(Azione.Costruisci(Lui, TipoAzione.ScuolaConIVicini, isolato)))
                        Prova(Azione.Costruisci(Lui, TipoAzione.ScuolaAPagamento, isolato));
                    break;
                case VoceRichiesta.Parco:
                    if (!Prova(Azione.ParcoConIVicini(Lui, isolato))) Prova(Azione.ParcoAPagamento(Lui, isolato));
                    break;
                case VoceRichiesta.Polizia:
                    Prova(Azione.Costruisci(Lui, TipoAzione.PostoDiPolizia, isolato));
                    break;
                default:
                    Prova(Azione.CambiaQuota(Lui, isolato, Quota.Normale));
                    break;
            }
        }

        /// <summary>Priorita' 4, V58: assemblea se vengono almeno in 3 (non nei tuoi isolati), poi A1 agli indecisi piu' socievoli.</summary>
        private void SiAllargaAttivista()
        {
            Isolato bersaglio = Bersaglio(coesioneAlta: true);
            if (bersaglio == null) return;

            if (bersaglio.TenutoDa != Tu && Partecipanti(bersaglio) >= Par.PartecipantiMinimiRivale)
                Prova(Azione.Assemblea(Lui, bersaglio.Id));

            List<Abitante> indecisi = Indecisi(bersaglio);
            indecisi.Sort((a, b) => a.Socievolezza != b.Socievolezza ? b.Socievolezza.CompareTo(a.Socievolezza) : a.Id.CompareTo(b.Id));
            if (_p.SpintaPiena) indecisi.AddRange(Divisi(bersaglio));
            int fatte = 0;
            foreach (Abitante abitante in indecisi)
            {
                if (fatte == Par.ParlatePerAllargarsi) break;
                if (Prova(Azione.Parlare(Lui, abitante.Id))) fatte++;
            }
        }

        /// <summary>Priorita' 5, V59: prima l'aiuto (una volta), poi i militanti finche' ha tempo.</summary>
        private void Cresce()
        {
            if (Io.Denaro > Par.CreditiPerAiutare && _annunciato.HasValue)
            {
                Abitante aiutato = null;
                Isolato annunciato = _p.Quartiere.Isolati[_annunciato.Value];
                foreach (Abitante abitante in Indecisi(annunciato))
                    if (aiutato == null || abitante.Sostegno(Lui) > aiutato.Sostegno(Lui)) aiutato = abitante;
                if (aiutato == null && _p.SpintaPiena)
                {
                    List<Abitante> divisi = Divisi(annunciato);
                    if (divisi.Count > 0) aiutato = divisi[0];
                }
                if (aiutato != null) Prova(Azione.Aiutare(Lui, aiutato.Id));
            }

            foreach (Abitante abitante in _p.Quartiere.Abitanti)
            {
                if (Io.Tempo < Par.TempoAzione) break;
                if (_p.EMilitante(abitante, Lui)) Prova(Azione.ChiedereAUnMilitante(Lui, abitante.Id));
            }
        }

        private List<Abitante> Indecisi(Isolato isolato)
        {
            var indecisi = new List<Abitante>();
            foreach (Abitante abitante in isolato.Abitanti)
                if (_p.PosizioneDi(abitante).Tipo == TipoPosizione.Nessuno) indecisi.Add(abitante);
            return indecisi;
        }

        /// <summary>
        /// T36: i divisi, dopo gli indecisi. Prima chi e' piu' vicino a passare con lui (il suo vantaggio di sostegno
        /// su di te piu' alto), a parita' l'id piu' basso.
        /// </summary>
        private List<Abitante> Divisi(Isolato isolato)
        {
            var divisi = new List<Abitante>();
            foreach (Abitante abitante in isolato.Abitanti)
                if (_p.PosizioneDi(abitante).Tipo == TipoPosizione.Diviso) divisi.Add(abitante);
            divisi.Sort((a, b) =>
            {
                double va = a.Sostegno(Lui) - a.Sostegno(Tu), vb = b.Sostegno(Lui) - b.Sostegno(Tu);
                return va != vb ? vb.CompareTo(va) : a.Id.CompareTo(b.Id);
            });
            return divisi;
        }

        /// <summary>V27: chi verrebbe all'assemblea.</summary>
        private int Partecipanti(Isolato isolato)
        {
            int partecipanti = 0;
            foreach (Abitante abitante in isolato.Abitanti)
                if (abitante.Conosce(Lui) && (abitante.Sostegno(Lui) >= Par.SogliaSostegnoAssemblea
                                              || abitante.Socievolezza >= _p.SocievolezzaPerAssemblea(isolato.Id)))
                    partecipanti++;
            return partecipanti;
        }

        // --- Comune ---

        /// <summary>
        /// §5.1: se tieni almeno 5 isolati, il tuo isolato piu' debole (la quota piu' bassa di chi sta con te; a parita'
        /// l'id piu' basso). Resta lo stesso finche' e' tuo. La banda lo annuncia con una voce la prima volta.
        /// </summary>
        private bool Reazione(out Isolato debole, out bool appenaAnnunciato)
        {
            debole = null;
            appenaAnnunciato = false;
            if (_p.IsolatiTenuti(Tu) < Par.IsolatiPerVittoria)
            {
                _reazione = null;
                return false;
            }

            if (_reazione.HasValue && _p.Quartiere.Isolati[_reazione.Value].TenutoDa == Tu)
            {
                debole = _p.Quartiere.Isolati[_reazione.Value];
                return true;
            }

            double quotaMinima = double.MaxValue;
            foreach (Isolato isolato in _p.Quartiere.Isolati)
            {
                if (isolato.TenutoDa != Tu) continue;
                int conTe = 0;
                foreach (Abitante abitante in isolato.Abitanti)
                    if (_p.PosizioneDi(abitante).StaCon(Tu)) conTe++;
                double quota = (double)conTe / isolato.Abitanti.Count;
                if (quota < quotaMinima)
                {
                    quotaMinima = quota;
                    debole = isolato;
                }
            }

            _reazione = debole.Id;
            if (_p.Rivale == TipoRivale.BandaDelMercato)
            {
                _p.Annuncia(new Voce(Lui, debole.Id, _settimana, _settimana + 1));
                appenaAnnunciato = true;
            }

            return true;
        }

        /// <summary>
        /// V49: l'isolato annunciato, se e' stato annunciato prima di questa settimana ed e' ancora buono.
        /// Altrimenti ne sceglie uno, lo annuncia e restituisce null: si comincia la settimana dopo.
        /// </summary>
        private Isolato Bersaglio(bool coesioneAlta)
        {
            if (_annunciato.HasValue && Valido(_p.Quartiere.Isolati[_annunciato.Value]))
                return _settimanaAnnuncio < _settimana ? _p.Quartiere.Isolati[_annunciato.Value] : null;

            Isolato scelto = null;
            foreach (Isolato isolato in _p.Quartiere.Isolati)
            {
                if (!Valido(isolato)) continue;
                bool meglio = scelto == null
                              || (coesioneAlta ? isolato.Coesione > scelto.Coesione : isolato.Coesione < scelto.Coesione);
                if (meglio) scelto = isolato;
            }

            _annunciato = scelto?.Id;
            if (scelto == null) return null;
            _settimanaAnnuncio = _settimana;
            _p.Annuncia(new Voce(Lui, scelto.Id, _settimana, _settimana + 1));
            return null;
        }

        /// <summary>Confina con un isolato suo e non e' suo; senza isolati, si riparte dal proprio.</summary>
        private bool Valido(Isolato isolato)
        {
            if (isolato.TenutoDa == Lui || isolato.ChiusoA(Lui, _settimana)) return false;
            bool nessunoMio = true;
            foreach (Isolato mio in _p.Quartiere.Isolati)
                if (mio.TenutoDa == Lui) nessunoMio = false;
            return nessunoMio ? isolato.Id == Io.IsolatoDiPartenza : ConfinaConUnoMio(isolato.Id);
        }

        private bool ConfinaConUnoMio(int isolato)
        {
            foreach (Isolato mio in _p.Quartiere.Isolati)
                if (mio.TenutoDa == Lui && Rete.Confinanti(mio.Id, isolato)) return true;
            return false;
        }

        private Abitante ChiTiSegueDiPiu(Isolato isolato)
        {
            Abitante scelto = null;
            foreach (Abitante abitante in isolato.Abitanti)
                if (_p.PosizioneDi(abitante).Segue(Tu) && (scelto == null || abitante.Sostegno(Tu) > scelto.Sostegno(Tu)))
                    scelto = abitante;
            return scelto;
        }

        private static int PerSostegnoVersoDiTe(Abitante a, Abitante b) =>
            a.Sostegno(Tu) != b.Sostegno(Tu) ? b.Sostegno(Tu).CompareTo(a.Sostegno(Tu)) : a.Id.CompareTo(b.Id);

        /// <summary>Solo azioni permesse: prima PuoFare, poi Esegui.</summary>
        private bool Prova(Azione azione)
        {
            MotivoRifiuto motivo = _p.PuoFare(azione);
            if (motivo == MotivoRifiuto.Nessuno) return _p.Esegui(azione).Fatta;
            return ProvaIlPiccolo(azione, motivo);
        }

        /// <summary>
        /// Fermento 1.0: l'intero non si puo' (crediti, tempo o spazio)? Il piccolo, se l'edificio ce l'ha. Senza
        /// CaselleEPiccoli non si prova niente in piu'.
        /// </summary>
        private bool ProvaIlPiccolo(Azione intera, MotivoRifiuto motivo)
        {
            if (!Par.CaselleEPiccoli || intera.Da == Azione.Piccolo) return false;
            if (motivo != MotivoRifiuto.DenaroInsufficiente && motivo != MotivoRifiuto.TempoInsufficiente
                && motivo != MotivoRifiuto.LottiPieni && motivo != MotivoRifiuto.MetaOccupata)
                return false;
            bool haPiccolo = intera.Tipo == TipoAzione.ParcoConIVicini || intera.Tipo == TipoAzione.ParcoAPagamento
                || Partita.Costruisce(intera.Tipo) && Partita.HaVersionePiccola(Partita.EdificioDi(intera.Tipo));
            if (!haPiccolo) return false;
            Azione piccola = intera with { Da = Azione.Piccolo };
            return _p.PuoFare(piccola) == MotivoRifiuto.Nessuno && _p.Esegui(piccola).Fatta;
        }
    }
}
