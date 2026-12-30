using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;
using UnityEngine.UIElements;
using static Taito.Gioco.Elementi;

namespace Taito.Gioco
{
    /// <summary>
    /// T66 «Prima chi, poi che cosa»: il pannello del gruppo nella colonna di destra (o nel riquadro sopra la mappa). In cima
    /// quante persone e di quali isolati, poi i nomi (prima chi e' piu' vicino a seguirti), i filtri che cambiano qualcosa, le
    /// azioni possibili per almeno uno con costo ed effetto totale (− e + per scegliere a quante), «Non ora» con il motivo.
    /// Con il gruppo tutto in un isolato anche le azioni dell'isolato; con due persone esatte Far incontrare.
    /// I conti (le anteprime di ognuno) si rifanno solo quando cambiano la partita, il gruppo o il numero.
    /// </summary>
    public sealed class PannelloGruppo
    {
        private const IdFazione Tu = IdFazione.Giocatore;

        private readonly Avvio _avvio;
        private readonly Selezione _selezione;
        private readonly Suggerimento _suggerimento;
        private readonly Action<Azione> _fai;

        private readonly ContiDelGruppo _conti = new ContiDelGruppo();

        /// <summary>Si chiede di dare l'ordine: l'azione e chi lo riceve, in ordine.</summary>
        public Action<TipoAzione, IReadOnlyList<int>> Ordina { get; set; }

        /// <summary>Il mouse e' sopra un'azione (i numeri sulla mappa), o null.</summary>
        public Action<Gruppo.Conto> Punta { get; set; }

        /// <summary>Dopo − e +: ridisegnare.</summary>
        public Action Ridisegna { get; set; }

        /// <summary>I conti in memoria (per le misure e i test).</summary>
        public ContiDelGruppo Conti => _conti;

        /// <summary>L'azione da far pulsare (obiettivo guidato), o null.</summary>
        public TipoAzione? Indicata { get; set; }

        public PannelloGruppo(Avvio avvio, Selezione selezione, Suggerimento suggerimento, Action<Azione> fai)
        {
            _avvio = avvio;
            _selezione = selezione;
            _suggerimento = suggerimento;
            _fai = fai;
        }

        /// <summary>Rifa i conti solo se sono cambiati la partita o il gruppo.</summary>
        public void Calcola(Partita p, IReadOnlyList<int> ids) => _conti.Calcola(p, _avvio.Versione, ids);

        /// <summary>Il conto di un'azione per il gruppo calcolato (null se non c'e').</summary>
        public Gruppo.Conto ContoDi(TipoAzione tipo) => _conti.ContoDi(tipo);

        public Gruppo.Calcolo CalcoloDi(TipoAzione tipo) => _conti.CalcoloDi(tipo);

        /// <summary>− e +: a quante persone.</summary>
        public void Cambia(Partita p, TipoAzione tipo, int di)
        {
            _conti.Cambia(p, tipo, di);
            Ridisegna?.Invoke();
        }

        /// <summary>
        /// Il pannello di un gruppo scelto (<paramref name="dallIsolato"/> falso) o la sezione «Le sue persone» della scheda
        /// dell'isolato (vero: niente titolo, i filtri scelgono un gruppo).
        /// </summary>
        public void Disegna(VisualElement dove, Partita p, IReadOnlyList<int> ids, IReadOnlyList<string> nomi, bool dallIsolato)
        {
            Calcola(p, ids);
            if (!dallIsolato)
            {
                List<int> isolati = Gruppo.Isolati(p, ids);
                dove.Add(Testo(Frasi.TitoloGruppo(ids.Count, isolati), "titolo"));
                Nomi(dove, p, nomi);
            }
            else dove.Add(Testo("LE SUE PERSONE", "sezione"));

            Filtri(dove, p, ids, dallIsolato);
            if (!dallIsolato) Comandi(dove, p, ids);
            Azioni(dove, p, ids, nomi, dallIsolato);
        }

        private void Nomi(VisualElement dove, Partita p, IReadOnlyList<string> nomi)
        {
            const int AlMassimo = 24;
            VisualElement fila = Blocco("riga", "gruppo-nomi");
            foreach (int id in _conti.InOrdine.Take(AlMassimo))
            {
                Abitante a = p.Quartiere.Abitanti[id];
                Button nome = Pulsante(Frasi.NomeNelGruppo(p, nomi, id), () => _selezione.ApriDalGruppo(id), "gruppo-nome");
                if (p.Incerto(a)) nome.AddToClassList("incerto");
                else if (Gruppo.Segue(p, a)) nome.AddToClassList("segue");
                else if (Gruppo.Vicino(p, a)) nome.AddToClassList("vicino");
                _suggerimento?.Collega(nome, () => "Clic: la sua scheda (poi «Torna al gruppo»).");
                fila.Add(nome);
            }

            if (_conti.InOrdine.Count > AlMassimo) fila.Add(Testo($"e altri {_conti.InOrdine.Count - AlMassimo}", "piccolo", "attenuato"));
            dove.Add(fila);
        }

        private void Filtri(VisualElement dove, Partita p, IReadOnlyList<int> ids, bool dallIsolato)
        {
            List<(Gruppo.Filtro Filtro, int Restano)> utili = Gruppo.FiltriUtili(p, ids.ToList());
            if (utili.Count == 0) return;
            VisualElement fila = Blocco("riga", "gruppo-filtri");
            foreach ((Gruppo.Filtro f, int restano) in utili)
            {
                Gruppo.Filtro filtro = f;
                Button b = Pulsante($"{Frasi.NomeFiltro(f, p.Rivale)} {restano}",
                    () => _selezione.SelezionaGruppo(Gruppo.Filtra(p, ids, filtro), dallIsolato ? ComeScelto.Isolato : _selezione.Come),
                    "gruppo-filtro");
                _suggerimento?.Collega(b, () => Frasi.SpiegaFiltro(filtro, p.Parametri));
                fila.Add(b);
            }

            dove.Add(fila);
        }

        /// <summary>Ricorda il gruppo, togli chi ti segue gia' (gruppo richiamato), togli la scelta.</summary>
        private void Comandi(VisualElement dove, Partita p, IReadOnlyList<int> ids)
        {
            VisualElement fila = Blocco("riga", "gruppo-filtri");
            GruppiRicordati ricordati = _avvio.Gruppi;
            bool gia = ricordati.GiaRicordato(ids);
            string testo = gia ? Frasi.GiaRicordato : ricordati.Pieno ? Frasi.GruppiPieni : Frasi.RicordaIlGruppo;
            Button ricorda = Pulsante(testo, () => _avvio.RicordaGruppo(ids), "gruppo-filtro", "ricorda");
            ricorda.SetEnabled(!gia && !ricordati.Pieno);
            fila.Add(ricorda);
            if (_selezione.Richiamato)
            {
                List<int> seguono = ids.Where(id => Gruppo.Segue(p, p.Quartiere.Abitanti[id])).ToList();
                if (seguono.Count > 0 && seguono.Count < ids.Count)
                    fila.Add(Pulsante(Frasi.TogliChiTiSegue(seguono.Count),
                        () => _selezione.SelezionaGruppo(ids.Except(seguono), ComeScelto.Ricordato), "gruppo-filtro"));
            }

            fila.Add(Pulsante(Frasi.TogliLaScelta, _selezione.Togli, "gruppo-filtro"));
            dove.Add(fila);
            RicordatiSeCe(dove, p);
        }

        /// <summary>I gruppi ricordati, solo se ce n'e' almeno uno: clic per richiamarlo, × per toglierlo.</summary>
        public void RicordatiSeCe(VisualElement dove, Partita p)
        {
            GruppiRicordati ricordati = _avvio.Gruppi;
            if (ricordati.Quanti == 0) return;
            dove.Add(Testo(Frasi.TitoloRicordati, "sezione"));
            VisualElement fila = Blocco("riga", "gruppo-filtri");
            for (int i = 0; i < ricordati.Quanti; i++)
            {
                int indice = i;
                VisualElement uno = Blocco("riga", "ricordato");
                Button richiama = Pulsante($"{i + 1}. {Frasi.NomeRicordato(p, ricordati.Tutti[i], i)}", () => _selezione.Richiama(indice), "gruppo-filtro");
                _suggerimento?.Collega(richiama, () => Frasi.SpiegaRicordato(indice));
                uno.Add(richiama);
                Button togli = Pulsante("×", () => _avvio.TogliGruppo(indice), "gruppo-filtro", "togli-ricordato");
                _suggerimento?.Collega(togli, () => Frasi.Togli);
                uno.Add(togli);
                fila.Add(uno);
            }

            dove.Add(fila);
        }

        private void Azioni(VisualElement dove, Partita p, IReadOnlyList<int> ids, IReadOnlyList<string> nomi, bool dallIsolato)
        {
            if (!dallIsolato) dove.Add(Testo(Frasi.FaiSubito.ToUpperInvariant(), "sezione")); // nell'isolato: sotto «Le sue persone»
            var nonOra = new List<(string Nome, string Motivo)>();
            int fatte = 0;
            foreach (TipoAzione tipo in _conti.Azioni)
            {
                Gruppo.Conto c = _conti.ContoDi(tipo);
                if (!c.Possibile)
                {
                    nonOra.Add((Frasi.NomeBreve(tipo), c.PossibiliVisti + c.PossibiliIncerti > 0 ? Frasi.RifiutoAzione(tipo, MancaRisorsa(p, _conti.CalcoloDi(tipo)), p) : Frasi.NonOraDelGruppo(_conti.CalcoloDi(tipo), p)));
                    continue;
                }

                dove.Add(RigaDelConto(p, c));
                fatte++;
            }

            // Fermento 2f: con due persone esatte, farle incontrare.
            if (!dallIsolato && ids.Count == 2 && ElencoAzioni.Accesa(p.Parametri, TipoAzione.FarIncontrare))
            {
                VoceAzione incontro = ElencoAzioni.Voce(p, ElencoAzioni.Incontro(ids[0], ids[1]));
                if (incontro.Possibile)
                {
                    dove.Add(RigaAzione(incontro, p, _fai, _suggerimento, Frasi.NomeBreve(TipoAzione.FarIncontrare)));
                    fatte++;
                }
                else nonOra.Add((Frasi.NomeBreve(TipoAzione.FarIncontrare), Frasi.RifiutoAzione(TipoAzione.FarIncontrare, incontro.Motivo, p)));
            }

            if (fatte == 0) dove.Add(Testo("Niente, adesso.", "piccolo", "attenuato"));
            if (nonOra.Count > 0)
            {
                Label riga = Testo($"{Frasi.NonOra}: {string.Join(", ", nonOra.Select(n => Frasi.Minuscola(n.Nome)))}", "non-ora");
                _suggerimento?.Collega(riga, () => string.Join("\n", nonOra.Select(n => $"{n.Nome}: {n.Motivo}")));
                dove.Add(riga);
            }

            ControLaPaura(dove, p, Rimedi.FermatiDallaPaura(p, ids), nomi, _fai, _suggerimento); // T72

            // Il gruppo tutto in un isolato: anche le azioni dell'isolato (la Difesa respinta chiede sempre il secondo clic).
            List<int> isolati = Gruppo.Isolati(p, ids);
            if (!dallIsolato && isolati.Count == 1)
            {
                dove.Add(Testo($"ISOLATO {isolati[0]}", "sezione"));
                var voci = ElencoAzioni.PerIsolato(p, isolati[0]);
                foreach (VoceAzione voce in voci.Where(v => v.Possibile)) dove.Add(RigaAzione(voce, p, _fai, _suggerimento));
                List<VoceAzione> no = voci.Where(v => !v.Possibile).ToList();
                if (no.Count > 0)
                {
                    Label riga = Testo($"{Frasi.NonOra}: {string.Join(", ", no.Select(v => Frasi.Minuscola(Frasi.NomeBreve(v.Tipo))))}", "non-ora");
                    _suggerimento?.Collega(riga, () => string.Join("\n", no.Select(v => $"{Frasi.NomeBreve(v.Tipo)}: {Frasi.RifiutoAzione(v.Tipo, v.Motivo, p)}")));
                    dove.Add(riga);
                }
            }
        }

        /// <summary>Nessuno per tempo o crediti: che cosa manca per il primo dell'ordine.</summary>
        private static MotivoRifiuto MancaRisorsa(Partita p, Gruppo.Calcolo c)
        {
            Anteprima a = c.Possibili[0].Anteprima;
            return a.Tempo > p.Fazione(Tu).Tempo ? MotivoRifiuto.TempoInsufficiente : MotivoRifiuto.DenaroInsufficiente;
        }

        /// <summary>Un'azione per il gruppo: icona, nome, tasto, a quanti, costo ed effetto totale; − e +; il limite.</summary>
        private VisualElement RigaDelConto(Partita p, Gruppo.Conto c)
        {
            TipoAzione tipo = c.Tipo;
            VisualElement riga = Blocco("riga", "gruppo-azione-riga");
            Button pulsante = Pulsante("", () => Ordina?.Invoke(tipo, c.Destinatari), "azione", "gruppo-azione");
            VisualElement testa = Blocco("riga", "riga-centrata");
            var icona = new Icona(tipo);
            icona.AddToClassList("gruppo-azione-icona");
            testa.Add(icona);
            testa.Add(Testo(Frasi.NomeBreve(tipo), "azione-nome"));
            string tasto = BarraAzioni.Tasto(new ElencoAzioni.PostoBarra(tipo));
            if (tasto != null) testa.Add(Testo(tasto, "gruppo-tasto"));
            pulsante.Add(testa);
            pulsante.Add(Testo(Frasi.RigaDelConto(c, p.Rivale), "piccolo", "gruppo-conto"));
            if (Frasi.LimiteDelConto(c) is string limite) pulsante.Add(Testo(limite, "piccolo", "gruppo-limite"));
            if (tipo == TipoAzione.Parlare && Frasi.ParlareDaPoco(p, c.Destinatari) is string daPoco) pulsante.Add(Testo(daPoco, "piccolo", "gruppo-limite")); // T69
            if (tipo == TipoAzione.Parlare && Frasi.ParlareNonToglieLaPaura(p, c.Destinatari) is string paura) pulsante.Add(Testo(paura, "piccolo", "gruppo-limite")); // T72
            if (Indicata == tipo) pulsante.AddToClassList("indicata");
            pulsante.RegisterCallback<PointerEnterEvent>(_ => Punta?.Invoke(c));
            pulsante.RegisterCallback<PointerLeaveEvent>(_ => Punta?.Invoke(null));
            _suggerimento?.Collega(pulsante, () => EffettoERischio(tipo, p));
            riga.Add(pulsante);

            if (c.MassimoConLeRisorse > 1)
            {
                VisualElement piuMeno = Blocco("gruppo-piu-meno");
                Button meno = Pulsante("−", () => Cambia(p, tipo, -1), "passo");
                Button piu = Pulsante("+", () => Cambia(p, tipo, +1), "passo");
                meno.SetEnabled(c.Destinatari.Count > 1);
                piu.SetEnabled(c.Destinatari.Count < c.MassimoConLeRisorse);
                _suggerimento?.Collega(meno, () => "A una persona in meno (l'ultima nell'ordine).");
                _suggerimento?.Collega(piu, () => "A una persona in più.");
                piuMeno.Add(piu);
                piuMeno.Add(meno);
                riga.Add(piuMeno);
            }

            return riga;
        }
    }
}
