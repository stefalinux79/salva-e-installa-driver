# Salva e Installa Driver

Applicazione Windows (WinForms, .NET Framework 4.x) per **salvare** e **reinstallare** i driver di terze parti presenti nel *driver store* di Windows.

Utile prima di formattare il PC, dopo un aggiornamento problematico o per clonare i driver su un'altra macchina.

## Funzionalità

- Elenco dei driver installati tramite `pnputil /enum-drivers` (INF originale, produttore, classe, versione, firmatario)
- Backup selettivo dei driver in una cartella e/o in un archivio ZIP
- Esportazione dell'elenco in CSV
- Installazione dei driver da una cartella di backup
- Punto di ripristino di sistema opzionale prima dell'installazione
- Interfaccia grafica e interfaccia a riga di comando
- Modalità limitata (senza privilegi di amministratore) per il solo backup
- Test automatico integrato (`--selftest`)

## Requisiti

- Windows 10 / 11 (x64)
- .NET Framework 4.x (già incluso in Windows)
- Privilegi di amministratore per l'installazione dei driver

## Compilazione

Il progetto usa il compilatore C# incluso in Windows (`csc.exe`), senza Visual Studio.

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Genera `SalvaInstallaDriver.exe` nella cartella principale.

## Uso da riga di comando

```text
SalvaInstallaDriver.exe --list
SalvaInstallaDriver.exe --backup "D:\Backup Driver" --zip
SalvaInstallaDriver.exe --install "D:\Backup Driver" --yes
SalvaInstallaDriver.exe --selftest report.txt
SalvaInstallaDriver.exe --version
```

Codici di uscita: `0` successo, `1` errori, `2` uso errato, `5` privilegi di amministratore richiesti.

## Struttura del progetto

```text
.
├── build.ps1                     # Script di compilazione
├── SalvaInstallaDriver.exe       # Binario compilato
├── sorgente/                     # Archivio ZIP del sorgente
└── src/
    ├── Program.cs                # Entry point e interfaccia a riga di comando
    ├── Services.cs               # Enumerazione, backup e installazione driver
    ├── MainForm.cs               # Interfaccia grafica WinForms
    ├── app.manifest              # Manifest (richiesta elevazione)
    └── driver.ico                # Icona
```

## Avvertenza

Le operazioni sui driver possono rendere il sistema instabile. Crea sempre un punto di ripristino o un backup completo prima di installare driver diversi da quelli originali. Il software è fornito **senza alcuna garanzia**.

## Licenza

Distribuito con licenza **GNU General Public License v3.0**. Vedi il file [LICENSE](LICENSE).

Copyright (C) 2026 Lorizio Stefano
