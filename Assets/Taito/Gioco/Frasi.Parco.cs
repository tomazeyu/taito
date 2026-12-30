using System;
using System.Collections.Generic;
using System.Linq;
using Taito.Simulazione;

namespace Taito.Gioco
{
    // Quartiere vivo (T35): qualita' della vita, merito, parco e voce del parco. Numeri solo dal nucleo e da Parametri.
    public static partial class Frasi
    {
        public const string TitoloQualita = "QUALITÀ DELLA VITA";
        public const string PulsanteQualita = "Qualità";
        public const string TitoloLegendaQualita = "Qualità della vita";
        public const string SpiegaVistaQualita =
            "Colora gli isolati per qualità della vita invece che per chi li tiene; le persone restano dei loro colori. Un altro clic torna alla vista normale.";
        public const string LegendaVistaQualita = "Più scuro: qualità più alta. Il prato con il bordo chiaro è un parco.";

        /// <summary>Sopra l'isolato, subito dopo aver cominciato un parco: "Qui nasce un parco: pronto tra 3 settimane".</summary>
        public static string ReazioneParco(ParametriSimulazione p) => $"Qui nasce un parco: pronto {TraSettimane(p.SettimaneParco)}";

        /// <summary>Il numero intero della qualita' scritto sulla targa e nella vista Qualita'.</summary>
        public static int QualitaIntera(double qualita) => (int)Math.Round(qualita);

        private static string Di(IdFazione chi, TipoRivale rivale) => chi == IdFazione.Giocatore ? "di te" : DelRivale(rivale);

        private static string Elenco(IEnumerable<int> isolati)
        {
            List<string> numeri = isolati.Select(i => i.ToString()).ToList();
            if (numeri.Count <= 1) return string.Join("", numeri);
            return string.Join(", ", numeri.Take(numeri.Count - 1)) + " e " + numeri[numeri.Count - 1];
        }

        private static string GliIsolati(IReadOnlyCollection<int> isolati) =>
            isolati.Count == 1 ? $"l'isolato {isolati.First()}" : $"gli isolati {Elenco(isolati)}";

        private static string AgliIsolati(IReadOnlyCollection<int> isolati) =>
            isolati.Count == 1 ? $"all'isolato {isolati.First()}" : $"agli isolati {Elenco(isolati)}";

        /// <summary>
        /// La scheda dell'isolato: le tre voci con il perche', la qualita', il merito e il suo effetto a settimana
        /// ("Ambiente 50 → 75: parco +25"). Vuota se la regola e' spenta.
        /// </summary>
        /// <summary>Parte 4: chi aiuta la salute: la clinica o l'ambulatorio qui, altrimenti un servizio accanto.</summary>
        private static string ServizioDellaSalute(Partita p, Isolato b) =>
            p.Aperto(b, TipoEdificio.Clinica) ? "clinica qui"
            : p.Aperto(b, TipoEdificio.Ambulatorio) ? "ambulatorio qui"
            : "ambulatorio o clinica accanto";

        public static List<(string Voce, string Valore)> QualitaDellIsolato(Partita p, int id)
        {
            var righe = new List<(string, string)>();
            ParametriSimulazione par = p.Parametri;
            if (!par.QualitaEMerito) return righe;
            Isolato b = p.Quartiere.Isolati[id];

            righe.Add(("Qualità", $"{QualitaIntera(b.Qualita)}: media di ambiente, ricchezza e salute"));
            righe.Add(("Aspetto", AspettoDellIsolato(p, id))); // T48

            var perche = new List<string>();
            if (b.Parco(p.SettimanaInCorso) == StatoParco.Pronto) perche.Add($"parco +{Numero(par.AmbienteParco)}");
            if (p.ParcoProntoAccanto(id)) perche.Add($"parco accanto +{Numero(par.AmbienteParcoVicino)}");
            righe.Add(("Ambiente", perche.Count == 0
                ? Intero(b.Ambiente)
                : $"{Intero(b.AmbienteIniziale)} → {Intero(b.Ambiente)}: {string.Join(", ", perche)}"));

            bool pizzo = par.PizzoImpoverisce && p.PizzoPagatoQui(id);
            double fondoRicchezza = p.FondoRicchezza(b, pizzo);
            string ricchezza = Intero(b.Ricchezza);
            if (pizzo) ricchezza += $", va verso {Intero(fondoRicchezza)}: il pizzo toglie {Numero(par.CaloRicchezzaPizzo)}";
            else if (Intero(fondoRicchezza) != Intero(b.Ricchezza)) ricchezza += $", va verso {Intero(fondoRicchezza)}";
            righe.Add(("Ricchezza", ricchezza));

            double fondoSalute = p.FondoSalute(b);
            // Parte 4: l'aiuto dell'ambulatorio o della clinica, qui o accanto.
            double aiuto = p.AiutoSalute(id);
            string servizi = aiuto > 0 ? $"; {ServizioDellaSalute(p, b)} +{Numero(aiuto)}" : "";
            righe.Add(("Salute", Intero(fondoSalute) != Intero(b.Salute)
                ? $"{Intero(b.Salute)}, va verso {Intero(fondoSalute)} (con ambiente e ricchezza{servizi})"
                : aiuto > 0 ? $"{Intero(b.Salute)} (con {ServizioDellaSalute(p, b)} +{Numero(aiuto)})" : Intero(b.Salute)));

            if (b.TenutoDa == null)
            {
                righe.Add(("Merito", "non c'è: nessuno tiene l'isolato"));
                return righe;
            }

            double merito = b.Merito.Value;
            string quando = b.TenutoDa == IdFazione.Giocatore ? "l'hai preso" : $"l'ha preso {IlRivale(p.Rivale)}";
            righe.Add(("Merito", $"{ConSegno(Math.Round(merito))}: qualità {QualitaIntera(b.Qualita)}, era {QualitaIntera(b.QualitaAllaPresa)} quando {quando}"));
            righe.Add(("Effetto", EffettoDelMerito(p, b.TenutoDa.Value, merito)));
            if (RigaAbitudine(p, b) is string abitudine) righe.Add(("Abitudine", abitudine)); // T71
            return righe;
        }

        /// <summary>"sostegno a te +1,2 a persona; il rancore verso di te tende a scendere di 6".</summary>
        public static string EffettoDelMerito(Partita p, IdFazione chi, double merito)
        {
            double sostegno = p.SostegnoDalMerito(merito);
            double rancore = p.FondoRancoreDalMerito(merito);
            if (Math.Abs(sostegno) < 0.05 && Math.Abs(rancore) < 0.5) return "niente: il merito è zero";
            string testo = $"{Grandezza(Simulazione.Grandezza.Sostegno, chi, p.Rivale)} {ConSegno(sostegno)} a persona";
            if (Math.Abs(rancore) >= 0.5)
                testo += $"; il {Grandezza(Simulazione.Grandezza.Rancore, chi, p.Rivale)} tende a {(rancore < 0 ? "scendere" : "salire")} di {Intero(Math.Abs(rancore))}";
            return testo;
        }

        /// <summary>Il parco dell'isolato: in cantiere o pronto, e chi l'ha fatto. Null se non c'e'.</summary>
        public static string ParcoQui(Partita p, int id)
        {
            Isolato b = p.Quartiere.Isolati[id];
            StatoParco stato = b.Parco(p.SettimanaInCorso);
            if (stato == StatoParco.Nessuno) return null;
            string chi = b.ParcoDi == IdFazione.Giocatore ? "tuo" : b.ParcoDi == IdFazione.Rivale ? DelRivale(p.Rivale) : "";
            if (stato == StatoParco.Cantiere)
                return $"in cantiere ({chi}): pronto {TraSettimane(b.ParcoProntoDa - p.SettimanaInCorso)}";
            return $"pronto dalla settimana {b.ParcoProntoDa} ({chi})";
        }

        /// <summary>
        /// Nella scheda dell'isolato con il parco pronto: dove arriva la sua voce e con quanto, oppure perche' no; e i
        /// confinanti dove arriva gia' la voce di un altro parco. Il sostegno e' quello previsto ("fino a").
        /// </summary>
        public static List<string> VoceDaQui(Partita p, int id)
        {
            var righe = new List<string>();
            PrevisioneVoce pv = p.DoveArrivaLaVoce(id);
            if (pv.Motivo == MotivoVoce.RegolaSpenta || pv.Motivo == MotivoVoce.ParcoNonPronto) return righe;

            switch (pv.Motivo)
            {
                case MotivoVoce.IsolatoDiNessuno:
                    righe.Add("La voce del parco non gira: nessuno tiene l'isolato.");
                    return righe;
                case MotivoVoce.MeritoNonPositivo:
                    righe.Add($"La voce del parco non gira: serve un merito positivo, ora è {ConSegno(Math.Round(pv.Merito ?? 0))}.");
                    return righe;
            }

            string di = Di(pv.Chi.Value, p.Rivale);
            List<VoceVerso> arriva = pv.Vicini.Where(v => v.Motivo == MotivoVoce.Arriva).ToList();
            List<int> suoi = pv.Vicini.Where(v => v.Motivo == MotivoVoce.VicinoGiaSuo).Select(v => v.Isolato).ToList();
            if (arriva.Count > 0)
            {
                double quanto = arriva.Max(v => v.SostegnoPrevisto);
                righe.Add($"La voce del parco arriva {AgliIsolati(arriva.Select(v => v.Isolato).ToList())}: la gente parla bene {di}, fino a +{Numero(quanto)} a settimana a persona.");
            }
            else if (suoi.Count == pv.Vicini.Count)
            {
                string gia = pv.Chi == IdFazione.Giocatore ? "sono già tuoi" : $"sono già {DelRivale(p.Rivale)}";
                righe.Add($"La voce del parco non arriva a nessuno: i vicini {gia}.");
            }
            else if (!pv.Vicini.Any(v => v.Motivo == MotivoVoce.ArrivaDaUnAltroParco))
            {
                righe.Add("La voce del parco non arriva a nessuno.");
            }

            foreach (VoceVerso v in pv.Vicini.Where(v => v.Motivo == MotivoVoce.ArrivaDaUnAltroParco))
                righe.Add($"Nell'isolato {v.Isolato} arriva già la voce del parco dell'isolato {v.Parco}.");
            return righe;
        }

        /// <summary>
        /// Nella scheda dell'isolato raggiunto: "Il parco dell'isolato 5 fa parlare bene di te: fino a +0,6 a settimana a
        /// persona." Una riga per fazione, dal parco migliore (la stessa previsione dello scatto).
        /// </summary>
        public static List<string> VoceVersoQui(Partita p, int id)
        {
            var righe = new List<string>();
            foreach (IdFazione chi in new[] { IdFazione.Giocatore, IdFazione.Rivale })
                foreach (Isolato vicino in p.Quartiere.Isolati)
                {
                    if (!Rete.Confinanti(id, vicino.Id) || vicino.TenutoDa != chi) continue;
                    PrevisioneVoce pv = p.DoveArrivaLaVoce(vicino.Id);
                    VoceVerso verso = pv.Vicini.FirstOrDefault(v => v.Isolato == id && v.Motivo == MotivoVoce.Arriva);
                    if (verso == null) continue;
                    righe.Add($"Il parco dell'isolato {vicino.Id} fa parlare bene {Di(chi, p.Rivale)}: fino a +{Numero(verso.SostegnoPrevisto)} a settimana a persona.");
                }

            return righe;
        }

        /// <summary>
        /// L'anteprima di un parco: non cambia niente subito, quindi dice che cosa succedera' e quando, dove potra'
        /// arrivare la voce e il merito di oggi e quello stimato con il parco pronto.
        /// </summary>
        public static string AnteprimaParco(Partita p, Azione azione, int tempo, int denaro)
        {
            ParametriSimulazione par = p.Parametri;
            int id = azione.Bersaglio;
            var testo = new List<string>
            {
                $"Niente cambia subito. {Maiuscola(TraSettimane(par.SettimaneParco))}: ambiente +{Numero(par.AmbienteParco)} qui, +{Numero(par.AmbienteParcoVicino)} negli isolati confinanti."
            };

            if (par.VoceDelParco && par.QualitaEMerito)
            {
                List<int> nonTuoi = p.Quartiere.Isolati.Where(v => Rete.Confinanti(id, v.Id) && v.TenutoDa != azione.Chi).Select(v => v.Id).ToList();
                testo.Add(nonTuoi.Count > 0
                    ? $"Poi la voce del parco potrà arrivare {AgliIsolati(nonTuoi)} (oggi non {(nonTuoi.Count == 1 ? "è tuo" : "sono tuoi")})."
                    : "I confinanti sono già tutti tuoi: la voce del parco non avrebbe dove arrivare.");

                Isolato b = p.Quartiere.Isolati[id];
                double? stimato = p.MeritoStimatoConIlParco(id);
                if (b.Merito.HasValue && stimato.HasValue)
                    testo.Add($"Serve un merito positivo: oggi {ConSegno(Math.Round(b.Merito.Value))}, con il parco pronto circa {ConSegno(Math.Round(stimato.Value))} (stima, a parità del resto).");
            }

            testo.Add($"{Maiuscola(Costo(tempo, denaro))}.");
            return string.Join(" ", testo);
        }

        // --- Cronaca ---

        public static string ParcoCominciato(IdFazione chi, int isolato, int settimane, TipoRivale rivale) =>
            chi == IdFazione.Giocatore
                ? $"Hai cominciato un parco nell'isolato {isolato}: pronto {TraSettimane(settimane)}."
                : $"{Maiuscola(IlRivale(rivale))} ha cominciato un parco nell'isolato {isolato}: pronto {TraSettimane(settimane)}.";

        public static string ParcoFinito(IdFazione? di, int isolato, TipoRivale rivale) =>
            di == IdFazione.Giocatore ? $"Il tuo parco nell'isolato {isolato} è pronto."
            : di == IdFazione.Rivale ? $"Il parco {DelRivale(rivale)} nell'isolato {isolato} è pronto."
            : $"Il parco nell'isolato {isolato} è pronto.";

        public static string VoceArriva(VoceArrivata v, TipoRivale rivale) =>
            $"La voce del parco dell'isolato {v.Parco} arriva nell'isolato {v.Isolato}: la gente parla bene {Di(v.Chi, rivale)}.";

        /// <summary>"il parco dell'isolato 5, qui vicino" in "Perche' e' cambiata".</summary>
        public static string CausaVoceDelParco(int parco) => $"il parco dell'isolato {parco}, qui vicino";

        // --- Fumetti del parco finito (senza genere, asciutte) ---

        public static readonly string[] FumettoParcoDentro = { "Ora esco anche la sera.", "Finalmente un po' di verde.", "Una panchina, finalmente.", "Qui si respira." };
        public static readonly string[] FumettoParcoAccanto = { "Hai visto il parco qui accanto?", "Ci vado anch'io, al parco.", "Un parco a due passi.", "Stasera ci facciamo un giro." };

        // --- Guida ---

        /// <summary>Le basi della qualita' e del merito, in poche righe; vuote se la regola e' spenta.</summary>
        public static List<string> GuidaQualita(ParametriSimulazione p)
        {
            var righe = new List<string>();
            if (!p.QualitaEMerito) return righe;
            righe.Add("Qualità della vita di un isolato: la media di ambiente, ricchezza e salute, da 0 a 100.");
            righe.Add(p.PizzoImpoverisce
                ? $"Ricchezza e salute si spostano un po' ogni settimana verso il loro fondo; dove qualcuno paga il pizzo il fondo della ricchezza scende di {Numero(p.CaloRicchezzaPizzo)}."
                : "Ricchezza e salute si spostano un po' ogni settimana verso il loro fondo.");
            righe.Add($"Merito di chi tiene l'isolato: la qualità di oggi meno quella di quando l'ha preso. Ogni settimana tutti gli abitanti gli danno sostegno pari al merito diviso {Numero(1 / p.MeritoPerSostegno)} (al massimo ±{Numero(p.SostegnoMeritoMassimo)}); un merito positivo abbassa il rancore, uno negativo lo alza.");
            return righe;
        }

        private static VoceGuida GuidaParco(TipoAzione tipo, ParametriSimulazione p)
        {
            string requisito = tipo == TipoAzione.ParcoConIVicini
                ? $"In un tuo isolato con almeno {p.SeguaciParcoVicini} persone che ti seguono, insieme a loro."
                : $"In un tuo isolato, pagando {p.CostoParcoPagato} crediti: non servono persone che ti seguono.";
            string voce = p.VoceDelParco
                ? $" Poi la voce gira: ogni settimana, negli isolati confinanti che non tieni, tutti danno sostegno a chi tiene il parco, pari al suo merito diviso {Numero(1 / p.MeritoPerVoceDelParco)} (al massimo +{Numero(p.SostegnoVoceDelParcoMassimo)}); conta il parco vicino migliore."
                : "";
            return new VoceGuida(
                $"{requisito} Tra {p.SettimaneParco} settimane il parco è pronto: ambiente +{Numero(p.AmbienteParco)} qui e +{Numero(p.AmbienteParcoVicino)} negli isolati confinanti, quindi più qualità e più merito.{voce}",
                "Accanto a un isolato che vuoi prendere, dove il merito è già positivo o lo diventa con il parco.",
                "Non cambia niente subito; la voce non arriva se il merito non è positivo, né negli isolati già tuoi. Il parco resta all'isolato: se lo perdi, lavora per chi lo prende.");
        }

        public static List<string> GuidaSimboliParco(ParametriSimulazione p)
        {
            var righe = new List<string>();
            if (p.ParcoPossibile)
            {
                righe.Add("Parco in uno dei lotti in fondo all'isolato: prato, fontana, alberi e panchina. Con il recinto e un numero: il cantiere e le settimane che mancano.");
                if (p.VoceDelParco)
                    righe.Add("Nastro sottile da un parco a un isolato vicino, a fine settimana: la voce del parco che gira, nel colore di chi ci guadagna.");
            }

            if (p.QualitaEMerito)
            {
                righe.Add("Sulla targa, il numero nel riquadro chiaro: la qualità della vita. La freccetta chiara accanto: è salita o scesa con l'ultima settimana.");
                righe.Add("Pulsante «Qualità» in alto: colora gli isolati per qualità invece che per chi li tiene; un altro clic torna alla vista normale.");
            }

            return righe;
        }

        public const string LegendaParco = "parco; con il recinto: cantiere";
        public const string LegendaVoce = "nastro sottile da un parco: la voce che gira";
    }
}
