# Migrazione Avalonia — stato e prossimi passi

Documento unico che sostituisce i precedenti report di sviluppo (status, parity, known-issues,
testing, release, retirement, resume-point, audit). Il dettaglio per-workflow è nel dato strutturato
[feature-inventory.csv](./feature-inventory.csv). Per build, publish e uso consulta
[src/app/GitExtensions.Avalonia/README.md](../../src/app/GitExtensions.Avalonia/README.md).

## Stato attuale

- Avalonia è una shell UI incrementale sopra lo stesso motore Git (`GitCommands`, `GitExtensions.Extensibility`),
  settings e infrastruttura di traduzione. È il default della solution/debug launch e dello shortcut MSI
  configurato; WinForms resta installato come **Git Extensions (Classic)**.
- Stato di rilascio: **`INTERNAL_PREVIEW`**; il ritiro di WinForms è **BLOCCATO**. Al 2026-12-02, [feature-inventory.csv](./feature-inventory.csv) contiene 100 feature: 64 `PARTIALLY_MIGRATED`, 0 `COMPLETELY_MISSING`, 1 `BACKEND_AVAILABLE_UI_MISSING`, 16 `BLOCKED`, 16 `IMPLEMENTED_NOT_VERIFIED` e 3 `PLATFORM_SPECIFIC`. Restano aperte tutte le 25 feature P1; l'inventario non assegna lo stato `VERIFIED_PARITY`.
- Le soluzioni principale e Avalonia compilano su Linux con `--no-restore`; l'ultima esecuzione completa della suite Avalonia precedente a queste modifiche ha superato **384/384** test. I test mirati di impostazioni, commit, browser, alberi, viewer, confronto, difftool e stash passano **195/195**, inclusi commit e diff Git reali; la precedente esecuzione di browser e reporter errori ha superato **88/88** test. Sono state ripristinate API e namespace alterati dalla riformattazione e corretto il confronto di `ObjectId`. Due submodule sono riportati alla revisione precedente alla riformattazione. I test `GitCommands.Tests` compilano ma non sono eseguibili su Linux perché richiedono `Microsoft.WindowsDesktop.App`.
- Il commit di base `a187df7cf` ("code reformat") ha modificato 2011 file: ad esempio ha sostituito proprietà pubbliche usate internamente in `GitRevision` e `ChoiceSetting` con implementazioni esplicite delle interfacce. La riparazione va valutata sull'intero commit, senza ripristinare indiscriminatamente il working tree di porting.
- Piattaforma verificata: Ubuntu 26.04 x64, .NET SDK 10.0.x. Windows (runtime Avalonia, MSI), macOS, altre distro,
  SSH/credential helper e strumenti esterni non sono validati.
- Le modifiche di porting sono presenti nel working tree e non sono committate.

### Funzionalità presenti (parità e verifica variabili)

La tabella riassume le funzionalità attualmente disponibili e non certifica la parità con WinForms.
Stati, lacune e verifiche richieste sono mantenuti nel [feature inventory](./feature-inventory.csv).

| Area | Contenuto |
|---|---|
| Browse | Apertura/cambio repo, griglia revisioni con grafo, ref, worktree (selezione del relativo HEAD; apertura con doppio click o menu; rimozione con conferma; copia path e apertura cartella), filtro dell'albero per nome o percorso worktree, dettagli commit, diff testuale, dashboard recenti, filtro per messaggio/autore/committer |
| Working tree | Stage/unstage, Add files con anteprima e force (pathspec Git), stage righe selezionate (file tracciati modificati), discard/reset, stash (save/apply/pop/drop, parziale, opzioni, handoff conflitti), visualizzazione file ignorati, toggle e visualizzazione file assume-unchanged/skip-worktree |
| **Commit** | Amend, sign-off, no-verify, selezione template (git/registrati/settings; API di registrazione e rimozione plugin; espansione regex sul branch; editor nelle impostazioni), cronologia messaggi, autore, firma GPG/key, reset author (solo amend), commit-and-push (`AppSettings.ShowCommitAndPush`), validazioni messaggio con conferma, conferma su HEAD detached, conferma amend (`DontConfirmAmend`), precompilazione del messaggio da `MERGE_MSG`/messaggio salvato e dal commit HEAD all'attivazione di amend, script `BeforeCommit`/`AfterCommit` (`CommitWorkflow.cs`, `WorkingTreePanel`, `FormBrowse`) |
| Branch/tag | Crea (anche orphan/senza checkout), checkout (merge/reset/stash), rinomina, reset di un altro branch alla revisione selezionata con conferma, delete locale/forzato/remoto, tag lightweight/annotated e delete locale |
| Remoti | Gestione remoti, pull/push con opzioni (`PushWithOptionsAsync`), fetch, clone (branch/tag, senza checkout, profondità e ambito branch), init |
| Merge/rebase/pick | Merge con opzioni, rebase standard/interattivo/range/autosquash, conservazione merge e opzioni date (non combinabili con l'editor interattivo), editor todo in-app (pick/squash/fixup/edit/drop), cherry-pick/revert (anche merge commit), banner recovery continue/skip/abort, finestra conflitti + mergetool |
| Navigazione | Repository > Go to commit (Ctrl+G, qualsiasi espressione rev-parse) e Go to parent repository (da submodule); Commands > Commit... (Ctrl+K) |
| Layout | View: pannello sinistro e vista dettagli attivabili; lo split è persistente e viene riaperto dal comando Commit (LIFE-08) |
| Impostazioni commit | Composizione del messaggio nell'app, inserimento della seconda riga vuota, pulsante commit-and-push, template e regole di validazione (limiti di lunghezza, seconda riga e regex); applicazione al salvataggio (SET-05) |
| Impostazioni conferma | Conferme configurabili per amend, annullamento ultimo commit, commit su HEAD detached, rimozione stash e cambio worktree (SET-06) |
| Impostazioni generali | Opzioni per diff histogram, ricerca di soli rename esatti nella history e inclusione degli untracked nello stash automatico, oltre ai toggle già disponibili (SET-02) |
| Impostazioni blame | Ignore whitespace e rilevamento di righe spostate o copiate nel file o da altri file dello stesso commit (SET-04) |
| Sparse working copy | Repository > Sparse working copy: attivazione cone su directory e disattivazione con conferma (ADV-12) |
| Guida | Help > User manual apre la documentazione della versione corrente, con segnalazione degli errori del browser (LIFE-05) |
| About | Help > About Git Extensions mostra versione applicazione e Git, sistema operativo e runtime, con copia delle informazioni (LIFE-04) |
| Changelog e donazioni | Help > Change log mostra offline il changelog incluso nella distribuzione; Help > Donate apre la pagina del progetto (LIFE-06) |
| Errori inattesi | Dialogo locale con dettagli copiabili per le eccezioni del dispatcher e i task inoltrati da `FileAndForget`, senza invio automatico (LIFE-07) |
| Working tree extra | Add to .gitignore per file non tracciati (`IgnoreWorkflow`) |
| Confronto revisioni | Finestra `CompareRevisionsWindow` (file modificati + diff ricercabile) dal menu contestuale con 1-2 revisioni, branch o working tree, inclusi file non tracciati (HIST-05) |
| Viewer diff | Numeri di riga, colorazione approssimativa, ricerca, navigazione hunk e copia della selezione o della patch completa; opzioni whitespace e righe di contesto nei diff revisioni, confronto e stash; patch working tree non filtrata per preservare lo staging selettivo (DIFF-01) |
| Viewer immagini | Anteprima delle immagini archiviate nell'albero della revisione selezionata, con segnalazione degli errori di decodifica (DIFF-02) |
| Stash manager | Manage stashes... : lista, file e diff in anteprima, apply/pop/drop/clear all (ADV-09); Commands > Stash staged (git >= 2.35) |
| Albero file revisione | Tab "File tree": navigazione e filtro nella directory corrente, contenuto nel viewer, copia percorso relativo/assoluto, doppio click per la history e menu contestuale history/blame sul file alla revisione visualizzata (BROW-03) |
| Firma commit | Tab "Commit signature": verifica su richiesta della revisione selezionata e dettagli Git, con distinzione degli stati di firma e fiducia (BROW-04) |
| Filtri storia | Ricerca nel contenuto dei diff tramite espressione regolare; pulsante "More filters...": selezione multipla dei branch locali/remoti o espressioni manuali (wildcard/intervalli), distinzione maiuscole/minuscole, limite commit configurabile (zero illimitato), date da/a, path, hide merges, first parent, solo branch corrente, reflog, simplify by decoration (HIST-03) |
| Menu revisione | Copy (hash completo/corto, subject, hash+subject, author), confronto con HEAD, branch o working tree, rinomina dei branch locali e preparazione di commit fixup/squash/amend per la revisione selezionata (HIST-04; COM-02) |
| Bisect | Commands > Bisect: start, good/bad/skip sulla revisione corrente e stop; menu revisione: good/bad/skip su una revisione o start da due revisioni con conferma esplicita bad/good (HIST-06) |
| Lista file modificati | Menu contestuale: Copy path, Copy full path, Open file, Open with difftool, Reset file to selected revision or first parent (file tracciati non-submodule presenti nella destinazione; le eliminazioni sono escluse per evitare rimozioni non confermate), Show in folder e Show in file tree (DIFF-03) |
| Altro | Submodule ricorsivi, patch (create/apply/view), file history/blame, reflog con azioni reset e creazione branch, command log, archive, cleanup, verify, hotkey (5 azioni), script utente, menu Plugins opt-in (`IRepositoryCommandPlugin`), tema chiaro/scuro |

Convenzione per ogni workflow: classe testabile `src/app/GitUI.Avalonia/CommandsDialogs/<X>Workflow.cs` che costruisce
argomenti con `Commands.*`/`IGitModule` (mai un secondo motore Git); cablaggio in `FormBrowse`, `WorkingTreePanel`,
`RepoObjectsTree`; azioni distruttive con conferma e default "No"; test in `tests/app/UnitTests/GitUI.Avalonia.Tests/`.

### Fattori comuni delle funzionalità parziali

- **Viewer diff frammentati**: browser, confronto revisioni e stash dipendono dalla stessa lettura dei patch. Ora condividono ricerca, colorazione, navigazione hunk, opzioni whitespace e righe di contesto (`DIFF-01`, `HIST-05`, `ADV-09`); la patch del working tree resta non filtrata per proteggere stage/unstage/discard selettivi.
- **Opzioni e impostazioni incomplete**: pagine settings e opzioni dei dialoghi Git limitano contemporaneamente più workflow (`SET-01`, `SET-02`, `SET-04`, `REM-03`, `REM-04`, `ADV-03`); sono ora configurabili le regole di validazione del commit (`SET-05`) e le opzioni esistenti di diff histogram, rename esatti e stash automatico. La history usa la stessa preferenza sui rename per la lista e i dettagli, acquisita all'apertura; le altre lacune restano aperte.
- **Azioni contestuali e navigazione**: alberi, history, file modificati e worktree espongono solo un sottoinsieme delle azioni WinForms (`BROW-01`, `BROW-03`, `HIST-04`, `DIFF-03`, `ADV-11`). Il menu revisioni ora prepara commit autosquash e confronta branch o working tree; gli alberi repository e revisione offrono filtri senza distinzione tra maiuscole e minuscole, quello della revisione limitato alla directory corrente con copia dei percorsi.
- **Verifica e integrazioni di piattaforma**: molte voci restano parziali anche per test desktop, credenziali, rete, plugin o strumenti esterni non verificati; i test headless Linux non certificano la parità.

## Limiti e problemi noti

- **Traduzioni**: `English.xlf` è stato rigenerato e staged tramite `_UpdateEnglishTranslations`, eseguendo `TranslationApp` sotto Wine con runtime .NET Windows verificati; una seconda esecuzione non ha prodotto altre modifiche. Il controllo finale del target usa `findstr`, assente su Linux: XML, nuove chiavi e modifiche sono stati verificati separatamente. La localizzazione delle lingue tradotte e del pannello di ricerca AvaloniaEdit non è verificata; manca il selettore lingua. Non modificare gli XLF a mano.
- `GitUICommands.StartPushDialog` in Avalonia lancia `NotPorted`; si usa `PushWithOptionsAsync`.
- `GitCommands.Tests` non parte su Linux (richiede `Microsoft.WindowsDesktop.App`).
- Credenziali: il `CredentialsManager` non-Windows non supporta la scrittura; usare un credential helper di sistema (non testato).
- Plugin: i plugin legacy `IGitPlugin` restano WinForms; discovery MEF e plugin concreti non verificati; il contratto
  in `GitExtensions.Extensibility` richiede versionamento dell'interfaccia plugin al commit.
- Impostazioni: disponibili tema, editor hotkey e un sottoinsieme delle opzioni applicazione, Git, commit e conferme; mancano altre conferme, ordinamento, revision links, editor script, hook pull/push e hotkey completi.
- Packaging: solo publish portabile `linux-x64` (framework-dependent) + helper per launcher utente; MSI Windows mai costruito/testato;
  nessun pacchetto Linux. Integrazioni shell e associazioni protocollo puntano ancora a WinForms.
- Diagnostica persistente, accessibilità, sicurezza/provenance: non valutate.
- Lacune per workflow:
  - Commit: nessun test di processi script/hook Git reali; mancano a capo automatico e indentazione delle righe del messaggio. Fixup/squash/amend nel menu revisioni preparano un nuovo messaggio autosquash senza committare automaticamente; richiedono l'editor interno, chiedono conferma prima di sostituire una bozza e non si combinano con amend di HEAD. Gli omonimi metodi `IGitUICommands` restano `NotPorted`. L'editor template è nelle impostazioni ma non è accessibile direttamente dal selettore; questo viene aggiornato alla riapertura. Le regex di template e validazione hanno un limite di un secondo; errori di validazione interrompono il commit e sono segnalati, mentre gli errori dei template lasciano invariato il messaggio. Il flusso con editor esterno e la parità desktop non sono verificati end-to-end.
  - Branch/worktree: multi-delete, creazione/pruning/gestione worktree. Il reset di un altro branch richiede sempre conferma esplicita, senza opzione di checkout successivo o modalità limitata al fast-forward; i branch nei worktree sono esclusi e il flusso desktop non è verificato. La rimozione Avalonia usa `git worktree remove` senza `--force`, diversamente da WinForms: Git rifiuta worktree sporchi o bloccati. Il worktree principale e quello corrente sono protetti; il flusso di conferma positiva e aggiornamento della UI non è verificato end-to-end su desktop.
  - Pull/push: autenticazione e progresso remoto non verificati; fetch non verificato sugli effetti di rete.
  - Merge: strategy/log/message sono disponibili; parità delle opzioni e del template messaggio, side selection e binari nei conflitti, prompt di commit post-risoluzione ancora da verificare.
  - Rebase: l'azione reword richiede un editor del messaggio e non è supportata; la conservazione dei merge non è combinabile con l'editor interattivo in-app, che non ricostruisce la topologia dei merge. Le opzioni date sono mutuamente esclusive e incompatibili con interattivo/conservazione merge; per Git meno recenti viene usato `--preserve-merges`. Comportamento dell'editor di sequenza su Windows e flusso UI end-to-end non verificati.
  - Tag: firma GPG, force, push/delete remoto. Cherry-pick/revert: `-x` per una revisione e multi-selezione di commit non-merge sono disponibili; modifica del messaggio e parità dei dialoghi restano incomplete.
  - Reset: pulizia non tracciati, test dedicati keep/merge. Stash: l'anteprima non consente di applicare singole modifiche come il viewer WinForms.
  - Bisect: la selezione dell'intervallo richiede esattamente due revisioni (WinForms consente più selezioni); la prima nell'ordine visualizzato è bad e la seconda good, entrambe mostrate nella conferma. La relazione di discendenza non viene verificata prima del comando Git; verifica UI end-to-end su desktop ancora necessaria.
  - Layout: la posizione delle informazioni commit (sotto/a sinistra/a destra) non è configurabile; la visibilità del pannello sinistro vale per la finestra corrente.
  - Guida: mancano l'help dei comandi e il riepilogo delle scorciatoie; apertura del browser su desktop non ancora verificata.
  - About: mancano crediti, collegamenti e dettagli aggiuntivi del dialogo WinForms; copia e finestra desktop non ancora verificate su piattaforme reali.
  - Aggiornamenti: il controllo e le notifiche non sono portati e il canale Linux non è definito. Il changelog è mostrato come testo Markdown, non formattato; il flusso desktop e l'apertura del browser per le donazioni non sono verificati.
  - Errori inattesi: il dialogo non copre errori fatali di processo o avvio prima dell'inizializzazione Avalonia e non include informazioni ambiente o invio GitHub del BugReporter WinForms. I dettagli possono contenere dati sensibili; l'utente deve verificarli prima di condividerli. Se il dialogo fallisce l'errore resta non gestito o viene tracciato dal gestore task; flusso desktop non verificato.
  - Working tree: raggruppamento dei file. Add files accetta un pathspec Git per riga invece della riga di comando WinForms: nomi contenenti newline non sono rappresentabili; il flusso desktop non è ancora verificato end-to-end.
  - Sparse working copy: il dialogo supporta solo l'attivazione cone con una directory per riga e la disattivazione; non modifica regole già attive né supporta l'editor non-cone WinForms. I nomi con newline non sono rappresentabili; Git può abilitare configurazione per-worktree e gestisce gli eventuali conflitti nel working tree. Uso desktop e versioni Git diverse da quella locale non verificati.
  - Diff viewer: confronto affiancato, word diff e syntax highlighting completo. Le opzioni whitespace e contesto non vengono memorizzate e non sono disponibili sul diff del working tree usato per lo staging; il contesto vuoto segue la configurazione Git. Nel confronto in sola lettura con il working tree la lista file è uno snapshot all'apertura e la patch è riletta alla selezione. La copia è disponibile per output che iniziano con un header `diff --git`, `diff --cc` o `diff --combined`; la navigazione riconosce header di hunk unificati standard, senza wrap e senza supporto per diff combinati; flusso desktop non verificato.
  - Immagini e binari: l'anteprima è disponibile solo nell'albero file della revisione; mancano confronto immagini, preview working tree e viewer per altri binari. I formati dipendono dal decoder Avalonia e solo PNG è stato testato; flusso desktop non verificato.
  - Impostazioni diff/blame: mancano impostazioni del diff e di visualizzazione del blame; le tre opzioni Git del blame vengono applicate alle successive richieste e persistite alla chiusura dell'app. Flusso desktop non verificato.
  - Filtri: la ricerca testuale usa un solo criterio alla volta; la parità completa con WinForms e l'uso su desktop restano da verificare. Albero revisione: filtro limitato alla directory corrente, non ricorsivo; ulteriori azioni contestuali mancanti e uso desktop da verificare. File history/blame: menu contestuali e opzioni blame mancanti; la history seleziona la prima voce se la revisione iniziale è assente; il blame iniziale usa esattamente revisione reale e percorso richiesti, mentre per revisioni artificiali ripiega sulla history.
  - Firma: verificata la firma GPG dei commit su Linux anche senza chiave pubblica; verifica firme dei tag e comportamento desktop ancora mancanti. Il dettaglio e la fiducia dipendono da Git e dal programma di verifica configurato.
  - Submodule: update/sync all, opzioni ricorsive e pull con opzioni complete di `FormPull`. Patch: whitespace/sign-off, mailbox da directory.
  - Diagnostica: command cache, verifica end-to-end di export/copy e delle azioni dal reflog, metadati oggetti in Verify.
  - Clone: mancanti repository personale e fork da hoster. L'opzione senza checkout disabilita temporaneamente la scelta del branch e l'inizializzazione submodule; quest'ultima mantiene la preferenza precedente. L'ambito branch predefinito segue Git (uno solo per clone shallow); l'autenticazione e il dialogo di processo remoto non sono ancora verificati. Git ignora `--depth` sui percorsi locali diretti: usare un URL `file://` per testare un clone shallow locale.

## Gate di rilascio

| Gate | Esito |
|---|---|
| Build | Soluzioni principale e Avalonia: pass su Linux; runtime e test WinForms da verificare su Windows |
| Funzionalità core | Fail (workflow parziali) |
| Integrità dati | Pass con limiti |
| Esecuzione Linux | Pass con limiti (Ubuntu 26.04 x64) |
| Compatibilità configurazione / Windows | Pass con limiti, nessun runtime Windows validato |
| Packaging | Fail |
| Sicurezza | Non testato |

## Prossimi passi (in ordine)

1. Su Windows: verificare runtime e test WinForms e le revisioni ripristinate dei due submodule.
2. Su Windows: verificare build e `update-loc.cmd`; rigenerare il catalogo dopo ulteriori modifiche alle stringhe, senza editarlo a mano.
3. Validare Avalonia su Windows (runtime, MSI, shortcut) e confronto affiancato con WinForms.
4. Chiudere le 25 lacune P1 ancora aperte, tra cui diff, commit, settings, conflitti, pull/push, worktree e plugin.
5. Completare le lacune P2/P3, incluse pagine impostazioni, editor script e hotkey completi e hook lifecycle pull/push.
6. Test end-to-end degli strumenti esterni (editor, diff/merge tool, SSH) e CI smoke con Xvfb.
7. Packaging Linux (AppImage/deb/rpm/Flatpak) e valutazione accessibilità/sicurezza.
8. Quando tutti i workflow raggiungono la parità: rimozione delle dipendenze WinForms e ritiro del Classic UI.
9. Non fare commit senza autorizzazione esplicita; convenzioni: CRLF, StyleCop, `is null`, test `Metodo_should_...`, AwesomeAssertions + NSubstitute.

## Comandi

- Build: `dotnet build eng/avalonia/GitExtensions.Avalonia.slnx /v:q`
- Test: `dotnet test tests/app/UnitTests/GitUI.Avalonia.Tests/GitUI.Avalonia.Tests.csproj -m:1 /nodeReuse:false`
