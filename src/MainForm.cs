// Salva e Installa Driver
// Copyright (C) 2026 Lorizio Stefano
// Licenza: GNU General Public License v3.0 - vedi il file LICENSE

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SalvaInstallaDriver
{
    public sealed class MainForm : Form
    {
        private static readonly Color Bg = Color.FromArgb(13, 21, 27);
        private static readonly Color PanelBg = Color.FromArgb(19, 30, 38);
        private static readonly Color Panel2 = Color.FromArgb(25, 39, 48);
        private static readonly Color Line = Color.FromArgb(41, 60, 72);
        private static readonly Color TextColor = Color.FromArgb(232, 242, 246);
        private static readonly Color Muted = Color.FromArgb(148, 176, 187);
        private static readonly Color Teal = Color.FromArgb(43, 179, 163);
        private static readonly Color TealDark = Color.FromArgb(20, 120, 111);
        private static readonly Color Gold = Color.FromArgb(255, 201, 60);
        private static readonly Color GoldDark = Color.FromArgb(154, 105, 10);
        private static readonly Color Coral = Color.FromArgb(224, 79, 73);
        private static readonly Color Info = Color.FromArgb(132, 200, 230);
        private static readonly Color Success = Color.FromArgb(118, 222, 158);
        private static readonly Color Warning = Color.FromArgb(255, 196, 110);

        private DataGridView grid;
        private BindingList<DriverInfo> drivers;
        private Button refreshButton;
        private Button selectAllButton;
        private Button deselectButton;
        private Button csvButton;
        private Button saveSelectedButton;
        private Button saveAllButton;
        private Button installButton;
        private Button openBackupButton;
        private Button elevateButton;
        private Button aboutButton;
        private Button browseButton;
        private Label adminBadge;
        private Label statusLabel;
        private Label modeLabel;
        private Label countLabel;
        private TextBox destinationBox;
        private CheckBox zipCheck;
        private CheckBox restoreCheck;
        private RichTextBox logBox;
        private ProgressBar progress;
        private ToolTip toolTip;
        private bool busy;
        private string lastBackupFolder;

        public MainForm()
        {
            Text = "Salva e Installa Driver";
            BackColor = Bg;
            ForeColor = TextColor;
            Font = new Font("Segoe UI", 9F);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(980, 650);
            Size = new Size(1180, 780);
            AutoScaleMode = AutoScaleMode.Dpi;
            DoubleBuffered = true;
            KeyPreview = true;

            try
            {
                Icon extracted = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (extracted != null) Icon = extracted;
            }
            catch { }

            drivers = new BindingList<DriverInfo>();
            toolTip = new ToolTip();
            toolTip.AutoPopDelay = 8000;
            toolTip.InitialDelay = 400;
            toolTip.ReshowDelay = 100;
            BuildUi();
            Shown += MainForm_Shown;
            FormClosing += MainForm_FormClosing;
            KeyDown += MainForm_KeyDown;
        }

        private void BuildUi()
        {
            SuspendLayout();

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 5;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 250));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            root.BackColor = Bg;
            root.Margin = new Padding(0);
            root.Padding = new Padding(0);

            root.Controls.Add(BuildHeader(), 0, 0);
            root.Controls.Add(BuildToolbar(), 0, 1);
            root.Controls.Add(BuildGrid(), 0, 2);
            root.Controls.Add(BuildBottom(), 0, 3);
            root.Controls.Add(BuildStatus(), 0, 4);

            Controls.Add(root);
            ResumeLayout(false);
        }

        private Control BuildHeader()
        {
            Panel header = new Panel();
            header.Dock = DockStyle.Fill;
            header.BackColor = PanelBg;
            header.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (LinearGradientBrush brush = new LinearGradientBrush(header.ClientRectangle, Color.FromArgb(23, 38, 47), Color.FromArgb(9, 17, 22), 0F))
                {
                    e.Graphics.FillRectangle(brush, header.ClientRectangle);
                }
                using (SolidBrush accent = new SolidBrush(Teal))
                {
                    e.Graphics.FillRectangle(accent, 0, header.Height - 3, header.Width, 3);
                }
            };

            Label title = new Label();
            title.Text = "Salva e Installa Driver";
            title.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
            title.ForeColor = TextColor;
            title.BackColor = Color.Transparent;
            title.AutoSize = true;
            title.Location = new Point(22, 14);
            header.Controls.Add(title);

            Label subtitle = new Label();
            subtitle.Text = "Backup e ripristino dei driver di terze parti (driver store)";
            subtitle.Font = new Font("Segoe UI", 9.5F);
            subtitle.ForeColor = Muted;
            subtitle.BackColor = Color.Transparent;
            subtitle.AutoSize = true;
            subtitle.Location = new Point(24, 56);
            header.Controls.Add(subtitle);

            FlowLayoutPanel right = new FlowLayoutPanel();
            right.Dock = DockStyle.Right;
            right.Width = 402;
            right.FlowDirection = FlowDirection.RightToLeft;
            right.WrapContents = false;
            right.BackColor = Color.Transparent;
            right.Padding = new Padding(0, 30, 18, 0);

            aboutButton = MakeButton("ABOUT", Panel2, TextColor, 76);
            aboutButton.Height = 30;
            aboutButton.Margin = new Padding(8, 0, 0, 0);
            aboutButton.Click += AboutButton_Click;
            toolTip.SetToolTip(aboutButton, "Informazioni sull'applicazione.");
            right.Controls.Add(aboutButton);

            elevateButton = MakeButton("ELEVA", Coral, Color.White, 88);
            elevateButton.Height = 30;
            elevateButton.Margin = new Padding(8, 0, 0, 0);
            elevateButton.Click += ElevateButton_Click;
            right.Controls.Add(elevateButton);

            adminBadge = new Label();
            adminBadge.AutoSize = false;
            adminBadge.Size = new Size(176, 30);
            adminBadge.TextAlign = ContentAlignment.MiddleCenter;
            adminBadge.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            adminBadge.BackColor = Color.FromArgb(70, 45, 32);
            adminBadge.ForeColor = Warning;
            adminBadge.Text = "MODALITÀ LIMITATA";
            adminBadge.Margin = new Padding(8, 0, 0, 0);
            right.Controls.Add(adminBadge);

            header.Controls.Add(right);
            return header;
        }

        private Control BuildToolbar()
        {
            Panel toolbar = new Panel();
            toolbar.Dock = DockStyle.Fill;
            toolbar.BackColor = PanelBg;
            toolbar.Padding = new Padding(16, 9, 16, 9);

            countLabel = new Label();
            countLabel.Dock = DockStyle.Right;
            countLabel.Width = 200;
            countLabel.TextAlign = ContentAlignment.MiddleRight;
            countLabel.ForeColor = Muted;
            countLabel.Font = new Font("Segoe UI", 8.5F);
            countLabel.Text = "0 driver";

            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.Dock = DockStyle.Fill;
            flow.FlowDirection = FlowDirection.LeftToRight;
            flow.WrapContents = false;
            flow.BackColor = Color.Transparent;

            refreshButton = MakeButton("Aggiorna", Teal, Color.White, 100);
            refreshButton.Click += RefreshButton_Click;
            flow.Controls.Add(refreshButton);

            selectAllButton = MakeButton("Seleziona tutti", Panel2, TextColor, 122);
            selectAllButton.Click += SelectAllButton_Click;
            flow.Controls.Add(selectAllButton);

            deselectButton = MakeButton("Deseleziona", Panel2, TextColor, 104);
            deselectButton.Click += DeselectButton_Click;
            flow.Controls.Add(deselectButton);

            csvButton = MakeButton("Esporta elenco", Panel2, TextColor, 120);
            csvButton.Click += CsvButton_Click;
            flow.Controls.Add(csvButton);

            toolbar.Controls.Add(countLabel);
            toolbar.Controls.Add(flow);
            return toolbar;
        }

        private Control BuildGrid()
        {
            grid = new DataGridView();
            grid.Dock = DockStyle.Fill;
            grid.Margin = new Padding(16, 0, 16, 8);
            grid.AutoGenerateColumns = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.MultiSelect = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.EnableHeadersVisualStyles = false;
            grid.BackgroundColor = Color.FromArgb(11, 18, 23);
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = Line;
            grid.ColumnHeadersHeight = 34;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.RowTemplate.Height = 28;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.DefaultCellStyle.BackColor = Color.FromArgb(15, 24, 30);
            grid.DefaultCellStyle.ForeColor = TextColor;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(27, 61, 71);
            grid.DefaultCellStyle.SelectionForeColor = Color.White;
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 9F);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(18, 28, 35);
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(24, 38, 47);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(160, 216, 227);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(24, 38, 47);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 0, 4, 0);
            grid.RowHeadersDefaultCellStyle.BackColor = PanelBg;

            DataGridViewCheckBoxColumn check = new DataGridViewCheckBoxColumn();
            check.DataPropertyName = "Selected";
            check.HeaderText = "";
            check.Width = 36;
            check.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            check.Resizable = DataGridViewTriState.False;
            check.FillWeight = 12;
            check.FlatStyle = FlatStyle.Flat;
            check.SortMode = DataGridViewColumnSortMode.NotSortable;
            grid.Columns.Add(check);

            AddColumn("Published", "Driver", 75);
            AddColumn("Original", "INF originale", 150);
            AddColumn("Provider", "Produttore", 165);
            AddColumn("ClassName", "Classe", 105);
            AddColumn("Version", "Versione", 145);
            AddColumn("Signer", "Firmatario", 155);

            grid.DataSource = drivers;
            grid.CellContentClick += Grid_CellContentClick;
            grid.CurrentCellDirtyStateChanged += Grid_CurrentCellDirtyStateChanged;
            grid.CellValueChanged += Grid_CellValueChanged;
            grid.CellDoubleClick += Grid_CellDoubleClick;
            grid.DataError += delegate(object sender, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };
            return grid;
        }

        private void AddColumn(string property, string header, int weight)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn();
            column.DataPropertyName = property;
            column.HeaderText = header;
            column.ReadOnly = true;
            column.SortMode = DataGridViewColumnSortMode.NotSortable;
            column.FillWeight = weight;
            column.DefaultCellStyle.Padding = new Padding(6, 0, 4, 0);
            grid.Columns.Add(column);
        }

        private Control BuildBottom()
        {
            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Fill;
            bottom.BackColor = PanelBg;
            bottom.Padding = new Padding(16, 8, 16, 10);

            TableLayoutPanel table = new TableLayoutPanel();
            table.Dock = DockStyle.Fill;
            table.ColumnCount = 1;
            table.RowCount = 3;
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            TableLayoutPanel destinationRow = new TableLayoutPanel();
            destinationRow.Dock = DockStyle.Fill;
            destinationRow.ColumnCount = 5;
            destinationRow.RowCount = 1;
            destinationRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
            destinationRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            destinationRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84));
            destinationRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
            destinationRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250));

            Label destinationLabel = new Label();
            destinationLabel.Text = "Destinazione:";
            destinationLabel.ForeColor = Muted;
            destinationLabel.TextAlign = ContentAlignment.MiddleLeft;
            destinationLabel.Dock = DockStyle.Fill;
            destinationRow.Controls.Add(destinationLabel, 0, 0);

            destinationBox = new TextBox();
            destinationBox.Dock = DockStyle.Fill;
            destinationBox.BackColor = Color.FromArgb(9, 17, 22);
            destinationBox.ForeColor = TextColor;
            destinationBox.BorderStyle = BorderStyle.FixedSingle;
            destinationBox.Font = new Font("Segoe UI", 9.5F);
            destinationBox.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Backup Driver");
            destinationRow.Controls.Add(destinationBox, 1, 0);
            toolTip.SetToolTip(destinationBox, "Cartella in cui verranno salvati i driver esportati.");

            browseButton = MakeButton("Sfoglia", Panel2, TextColor, 76);
            browseButton.Height = 30;
            browseButton.Margin = new Padding(6, 4, 0, 0);
            browseButton.Click += BrowseButton_Click;
            destinationRow.Controls.Add(browseButton, 2, 0);

            zipCheck = new CheckBox();
            zipCheck.Text = "ZIP";
            zipCheck.ForeColor = TextColor;
            zipCheck.AutoSize = true;
            zipCheck.Checked = false;
            zipCheck.Dock = DockStyle.Fill;
            zipCheck.Padding = new Padding(6, 8, 0, 0);
            destinationRow.Controls.Add(zipCheck, 3, 0);

            restoreCheck = new CheckBox();
            restoreCheck.Text = "Punto di ripristino";
            restoreCheck.ForeColor = Muted;
            restoreCheck.AutoSize = true;
            restoreCheck.Dock = DockStyle.Fill;
            restoreCheck.Padding = new Padding(6, 8, 0, 0);
            destinationRow.Controls.Add(restoreCheck, 4, 0);
            toolTip.SetToolTip(restoreCheck, "Crea un punto di ripristino di Windows prima di installare i driver.");
            toolTip.SetToolTip(zipCheck, "Crea anche un archivio ZIP del backup.");

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.FlowDirection = FlowDirection.LeftToRight;
            actions.WrapContents = false;
            actions.BackColor = Color.Transparent;
            actions.Padding = new Padding(0, 4, 0, 0);

            saveSelectedButton = MakeButton("Salva selezionati", Gold, Color.FromArgb(56, 39, 0), 150);
            saveSelectedButton.Click += SaveSelectedButton_Click;
            actions.Controls.Add(saveSelectedButton);

            saveAllButton = MakeButton("Salva tutti", Panel2, Gold, 116);
            saveAllButton.Click += SaveAllButton_Click;
            actions.Controls.Add(saveAllButton);

            installButton = MakeButton("Installa da cartella...", Coral, Color.White, 176);
            installButton.Click += InstallButton_Click;
            toolTip.SetToolTip(installButton, "Installa tutti i pacchetti INF presenti nella cartella scelta.");
            actions.Controls.Add(installButton);

            openBackupButton = MakeButton("Apri backup", Panel2, TextColor, 112);
            openBackupButton.Enabled = false;
            openBackupButton.Click += OpenBackupButton_Click;
            actions.Controls.Add(openBackupButton);

            Panel logPanel = new Panel();
            logPanel.Dock = DockStyle.Fill;
            logPanel.BackColor = Color.FromArgb(9, 17, 22);
            logPanel.Padding = new Padding(10, 6, 10, 8);

            Label logLabel = new Label();
            logLabel.Text = "REGISTRO";
            logLabel.Dock = DockStyle.Top;
            logLabel.Height = 18;
            logLabel.ForeColor = Muted;
            logLabel.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            logPanel.Controls.Add(logLabel);

            logBox = new RichTextBox();
            logBox.Dock = DockStyle.Fill;
            logBox.ReadOnly = true;
            logBox.BorderStyle = BorderStyle.None;
            logBox.BackColor = Color.FromArgb(8, 15, 20);
            logBox.ForeColor = Color.FromArgb(203, 226, 234);
            logBox.Font = new Font("Consolas", 8.5F);
            logBox.WordWrap = true;
            logBox.DetectUrls = false;
            logPanel.Controls.Add(logBox);
            logBox.BringToFront();

            table.Controls.Add(destinationRow, 0, 0);
            table.Controls.Add(actions, 0, 1);
            table.Controls.Add(logPanel, 0, 2);
            bottom.Controls.Add(table);
            return bottom;
        }

        private Control BuildStatus()
        {
            Panel status = new Panel();
            status.Dock = DockStyle.Fill;
            status.BackColor = Color.FromArgb(8, 15, 20);

            modeLabel = new Label();
            modeLabel.Dock = DockStyle.Right;
            modeLabel.Width = 210;
            modeLabel.TextAlign = ContentAlignment.MiddleRight;
            modeLabel.Padding = new Padding(0, 0, 16, 0);
            modeLabel.ForeColor = Muted;
            modeLabel.Font = new Font("Segoe UI", 8F);
            modeLabel.Text = "MODALITÀ LIMITATA";
            status.Controls.Add(modeLabel);

            FlowLayoutPanel left = new FlowLayoutPanel();
            left.Dock = DockStyle.Left;
            left.AutoSize = true;
            left.FlowDirection = FlowDirection.LeftToRight;
            left.WrapContents = false;
            left.Padding = new Padding(14, 5, 0, 0);
            left.BackColor = Color.Transparent;

            statusLabel = new Label();
            statusLabel.AutoSize = true;
            statusLabel.Text = "Pronto";
            statusLabel.ForeColor = Muted;
            statusLabel.Font = new Font("Segoe UI", 8F);
            left.Controls.Add(statusLabel);

            progress = new ProgressBar();
            progress.Style = ProgressBarStyle.Marquee;
            progress.MarqueeAnimationSpeed = 30;
            progress.Width = 120;
            progress.Height = 10;
            progress.Visible = false;
            progress.Margin = new Padding(12, 1, 0, 0);
            left.Controls.Add(progress);

            status.Controls.Add(left);
            return status;
        }

        private Button MakeButton(string text, Color backColor, Color foreColor, int width)
        {
            Button button = new Button();
            button.Text = text;
            button.Width = width;
            button.Height = 34;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = backColor;
            button.ForeColor = foreColor;
            button.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
            button.Margin = new Padding(0, 0, 8, 0);
            button.UseVisualStyleBackColor = false;
            return button;
        }

        private async void MainForm_Shown(object sender, EventArgs e)
        {
            UpdateAdminUi();
            Log("Salva e Installa Driver avviato.", Info);
            if (!Elevation.IsAdmin())
            {
                Log("Modalità limitata: il backup è disponibile; per installare i driver serve l'amministratore.", Warning);
            }
            await RefreshDriversAsync();
        }

        private async Task RefreshDriversAsync()
        {
            if (busy) return;
            SetBusy(true, "Lettura dei driver installati...");
            Log("Lettura del driver store di Windows...", Info);
            try
            {
                List<DriverInfo> list = await Task.Run(delegate { return DriverService.Enumerate(); });
                drivers = new BindingList<DriverInfo>(list);
                grid.DataSource = drivers;
                grid.Refresh();
                UpdateCountLabel();
                statusLabel.Text = "Pronto";
                Log(list.Count.ToString() + " driver trovati.", Success);
            }
            catch (Exception error)
            {
                Log("ERRORE: " + error.Message, Coral);
                MessageBox.Show(this, "Impossibile leggere i driver.\n\n" + error.Message, "Salva e Installa Driver", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false, null);
            }
        }

        private void SetBusy(bool value, string status)
        {
            busy = value;
            refreshButton.Enabled = !value;
            selectAllButton.Enabled = !value;
            deselectButton.Enabled = !value;
            csvButton.Enabled = !value;
            saveSelectedButton.Enabled = !value;
            saveAllButton.Enabled = !value;
            installButton.Enabled = !value;
            browseButton.Enabled = !value;
            destinationBox.Enabled = !value;
            zipCheck.Enabled = !value;
            restoreCheck.Enabled = !value;
            elevateButton.Enabled = !value;
            openBackupButton.Enabled = !value && !string.IsNullOrEmpty(lastBackupFolder);
            progress.Visible = value;
            UseWaitCursor = value;
            if (status != null) statusLabel.Text = status;
            else if (!value) statusLabel.Text = "Pronto";
        }

        private void UpdateCountLabel()
        {
            int selected = drivers.Count(delegate(DriverInfo driver) { return driver.Selected; });
            countLabel.Text = drivers.Count.ToString() + " driver · " + selected.ToString() + " selezionati";
        }

        private List<DriverInfo> GetSelected()
        {
            return drivers.Where(delegate(DriverInfo driver) { return driver.Selected; }).ToList();
        }

        private void UpdateAdminUi()
        {
            bool admin = Elevation.IsAdmin();
            if (admin)
            {
                adminBadge.Text = "AMMINISTRATORE";
                adminBadge.BackColor = Color.FromArgb(18, 82, 74);
                adminBadge.ForeColor = Color.FromArgb(170, 245, 225);
                elevateButton.Visible = false;
                modeLabel.Text = "BACKUP + INSTALLAZIONE";
            }
            else
            {
                adminBadge.Text = "SOLO BACKUP";
                adminBadge.BackColor = Color.FromArgb(70, 45, 32);
                adminBadge.ForeColor = Warning;
                elevateButton.Visible = true;
                modeLabel.Text = "BACKUP ATTIVO";
            }
        }

        private bool EnsureAdmin()
        {
            if (Elevation.IsAdmin()) return true;
            DialogResult result = MessageBox.Show(this,
                "L'installazione dei driver richiede i privilegi di amministratore.\n\n" +
                "L'applicazione verrà riaperta con i permessi elevati. Dopo il riavvio, ripeti l'operazione.",
                "Privilegi di amministratore",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);
            if (result == DialogResult.Yes)
            {
                if (Elevation.RelaunchElevated("--elevated"))
                {
                    Close();
                }
                else
                {
                    MessageBox.Show(this, "Riavvio come amministratore annullato o non riuscito.", "Salva e Installa Driver", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            return false;
        }

        private async Task SaveDriversAsync(bool all)
        {
            if (busy) return;
            List<DriverInfo> list = all ? drivers.ToList() : GetSelected();
            if (list.Count == 0)
            {
                MessageBox.Show(this, "Seleziona almeno un driver da salvare.", "Nessun driver selezionato", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string destination = destinationBox.Text.Trim();
            if (destination.Length == 0)
            {
                MessageBox.Show(this, "Scegli una cartella di destinazione.", "Cartella mancante", MessageBoxButtons.OK, MessageBoxIcon.Information);
                destinationBox.Focus();
                return;
            }
            string fullDestination;
            try
            {
                fullDestination = Path.GetFullPath(destination);
            }
            catch (Exception error)
            {
                MessageBox.Show(this, "Cartella non valida:\n" + error.Message, "Percorso non valido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string message = "Salvare " + list.Count.ToString() + " driver in:\n" + fullDestination + "\n\n";
            message += zipCheck.Checked ? "Verrà creato anche un archivio ZIP." : "Nessun archivio ZIP.";
            if (list.Count > 10) message += "\n\nIl backup di molti driver può richiedere diversi minuti.";
            DialogResult confirm = MessageBox.Show(this, message, "Conferma backup", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            SetBusy(true, "Salvataggio driver...");
            Log("Avvio backup di " + list.Count.ToString() + " driver...", Info);
            try
            {
                bool zip = zipCheck.Checked;
                BackupResult result = await Task.Run(delegate
                {
                    return BackupService.Create(list, fullDestination, zip, Log);
                });
                lastBackupFolder = result.Folder;
                openBackupButton.Enabled = true;
                Log("Backup completato: " + result.Saved.ToString() + " salvati, " + result.Failed.ToString() + " non riusciti.", result.Failed == 0 ? Success : Warning);
                string summary = "Driver salvati: " + result.Saved.ToString() + "\n";
                summary += "Non riusciti: " + result.Failed.ToString() + "\n\n";
                summary += "Cartella:\n" + result.Folder;
                if (!string.IsNullOrEmpty(result.ZipPath)) summary += "\n\nZIP:\n" + result.ZipPath;
                if (result.Failed > 0) summary += "\n\nControlla il registro per i dettagli.";
                MessageBox.Show(this, summary, result.Failed == 0 ? "Backup completato" : "Backup completato con errori", MessageBoxButtons.OK, result.Failed == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                if (result.Failed == 0)
                {
                    DialogResult open = MessageBox.Show(this, "Vuoi aprire la cartella del backup?", "Backup completato", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (open == DialogResult.Yes) OpenFolder(result.Folder);
                }
            }
            catch (UnauthorizedAccessException error)
            {
                Log("ERRORE: " + error.Message, Coral);
                MessageBox.Show(this, error.Message + "\n\nSe il sistema richiede privilegi elevati, usa ELEVA e ripeti il backup.", "Permessi insufficienti", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception error)
            {
                Log("ERRORE: " + error.Message, Coral);
                MessageBox.Show(this, "Backup non riuscito.\n\n" + error.Message, "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false, null);
            }
        }

        private async Task InstallDriversAsync()
        {
            if (busy) return;
            if (!EnsureAdmin()) return;

            string folder = null;
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Seleziona la cartella che contiene il backup dei driver (file INF).";
                dialog.ShowNewFolderButton = false;
                if (!string.IsNullOrEmpty(lastBackupFolder) && Directory.Exists(lastBackupFolder)) dialog.SelectedPath = lastBackupFolder;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                folder = dialog.SelectedPath;
            }

            int count = 0;
            try
            {
                count = Directory.GetFiles(folder, "*.inf", SearchOption.AllDirectories).Length;
            }
            catch (Exception error)
            {
                MessageBox.Show(this, "Impossibile leggere la cartella:\n" + error.Message, "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (count == 0)
            {
                MessageBox.Show(this, "Nessun file INF trovato nella cartella selezionata.", "Nessun driver", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string message = "Verranno installati " + count.ToString() + " pacchetti driver da:\n" + folder + "\n\n";
            message += "L'operazione può richiedere tempo e un riavvio del PC.\n";
            message += "Non spegnere il computer durante l'installazione.\n\nContinuare?";
            if (MessageBox.Show(this, message, "Conferma installazione", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            if (restoreCheck.Checked)
            {
                SetBusy(true, "Creazione punto di ripristino...");
                Log("Creazione del punto di ripristino...", Info);
                bool restoreOk = await Task.Run(delegate { return RestorePointService.Create(Log); });
                SetBusy(false, null);
                if (!restoreOk)
                {
                    DialogResult proceed = MessageBox.Show(this,
                        "Il punto di ripristino non è stato creato (System Restore potrebbe essere disattivato).\n\nContinuare comunque con l'installazione?",
                        "Punto di ripristino non creato",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning);
                    if (proceed != DialogResult.Yes) return;
                }
                else
                {
                    Log("Punto di ripristino creato.", Success);
                }
            }

            SetBusy(true, "Installazione driver...");
            Log("Avvio installazione da " + folder + "...", Info);
            try
            {
                InstallResult result = await Task.Run(delegate { return InstallService.Install(folder, Log); });
                Log("Installazione completata: " + result.Installed.ToString() + " ok, " + result.Failed.ToString() + " errori.", result.Failed == 0 ? Success : Warning);
                string summary = "Pacchetti installati: " + result.Installed.ToString() + "\n";
                summary += "Errori: " + result.Failed.ToString();
                if (result.RebootRequired) summary += "\n\nRiavvia il PC per completare l'installazione.";
                if (result.Failed > 0) summary += "\n\nControlla il registro per i dettagli.";
                MessageBox.Show(this, summary, result.Failed == 0 ? "Installazione completata" : "Installazione completata con errori", MessageBoxButtons.OK, result.Failed == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }
            catch (UnauthorizedAccessException error)
            {
                Log("ERRORE: " + error.Message, Coral);
                MessageBox.Show(this, error.Message, "Permessi insufficienti", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception error)
            {
                Log("ERRORE: " + error.Message, Coral);
                MessageBox.Show(this, "Installazione non riuscita.\n\n" + error.Message, "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false, null);
            }
        }

        private void Log(string message)
        {
            Log(message, null);
        }

        private void Log(string message, Color? color)
        {
            if (logBox == null) return;
            if (logBox.InvokeRequired)
            {
                try { logBox.BeginInvoke(new Action<string, Color?>(Log), new object[] { message, color }); } catch { }
                return;
            }
            Color selected = color.HasValue ? color.Value : Color.FromArgb(203, 226, 234);
            logBox.SelectionStart = logBox.TextLength;
            logBox.SelectionLength = 0;
            logBox.SelectionColor = Color.FromArgb(110, 135, 145);
            logBox.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] ");
            logBox.SelectionColor = selected;
            logBox.AppendText(message + Environment.NewLine);
            logBox.ScrollToCaret();
        }

        private void OpenFolder(string folder)
        {
            try
            {
                Process.Start("explorer.exe", "\"" + folder + "\"");
            }
            catch (Exception error)
            {
                Log("Impossibile aprire la cartella: " + error.Message, Warning);
            }
        }

        private async void RefreshButton_Click(object sender, EventArgs e)
        {
            await RefreshDriversAsync();
        }

        private void SelectAllButton_Click(object sender, EventArgs e)
        {
            foreach (DriverInfo driver in drivers) driver.Selected = true;
            grid.Refresh();
            UpdateCountLabel();
        }

        private void DeselectButton_Click(object sender, EventArgs e)
        {
            foreach (DriverInfo driver in drivers) driver.Selected = false;
            grid.Refresh();
            UpdateCountLabel();
        }

        private void CsvButton_Click(object sender, EventArgs e)
        {
            if (drivers.Count == 0)
            {
                MessageBox.Show(this, "L'elenco è vuoto.", "Nessun driver", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "Esporta elenco driver";
                dialog.Filter = "CSV (*.csv)|*.csv";
                dialog.FileName = "driver_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv";
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    DriverCsv.Write(dialog.FileName, drivers);
                    Log("Elenco esportato in " + dialog.FileName, Success);
                }
                catch (Exception error)
                {
                    Log("ERRORE export CSV: " + error.Message, Coral);
                    MessageBox.Show(this, "Impossibile esportare l'elenco.\n\n" + error.Message, "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private async void SaveSelectedButton_Click(object sender, EventArgs e)
        {
            await SaveDriversAsync(false);
        }

        private async void SaveAllButton_Click(object sender, EventArgs e)
        {
            await SaveDriversAsync(true);
        }

        private async void InstallButton_Click(object sender, EventArgs e)
        {
            await InstallDriversAsync();
        }

        private void BrowseButton_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Scegli dove salvare il backup dei driver.";
                dialog.ShowNewFolderButton = true;
                if (Directory.Exists(destinationBox.Text)) dialog.SelectedPath = destinationBox.Text;
                if (dialog.ShowDialog(this) == DialogResult.OK) destinationBox.Text = dialog.SelectedPath;
            }
        }

        private void OpenBackupButton_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(lastBackupFolder) && Directory.Exists(lastBackupFolder)) OpenFolder(lastBackupFolder);
            else MessageBox.Show(this, "Nessun backup disponibile in questa sessione.", "Apri backup", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void AboutButton_Click(object sender, EventArgs e)
        {
            ShowAboutDialog();
        }

        private void ShowAboutDialog()
        {
            using (Form dialog = new Form())
            {
                dialog.Text = "Informazioni";
                dialog.BackColor = Bg;
                dialog.ForeColor = TextColor;
                dialog.Font = new Font("Segoe UI", 9F);
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.MaximizeBox = false;
                dialog.MinimizeBox = false;
                dialog.ShowInTaskbar = false;
                dialog.ClientSize = new Size(400, 236);

                Panel dialogHeader = new Panel();
                dialogHeader.Location = new Point(0, 0);
                dialogHeader.Size = new Size(400, 74);
                dialogHeader.Paint += delegate(object s, PaintEventArgs pe)
                {
                    using (LinearGradientBrush brush = new LinearGradientBrush(dialogHeader.ClientRectangle, Color.FromArgb(23, 38, 47), Color.FromArgb(9, 17, 22), 0F))
                    {
                        pe.Graphics.FillRectangle(brush, dialogHeader.ClientRectangle);
                    }
                    using (SolidBrush accent = new SolidBrush(Teal))
                    {
                        pe.Graphics.FillRectangle(accent, 0, dialogHeader.Height - 3, dialogHeader.Width, 3);
                    }
                };

                Label aboutTitle = new Label();
                aboutTitle.Text = "Salva e Installa Driver";
                aboutTitle.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
                aboutTitle.ForeColor = TextColor;
                aboutTitle.BackColor = Color.Transparent;
                aboutTitle.AutoSize = true;
                aboutTitle.Location = new Point(20, 14);
                dialogHeader.Controls.Add(aboutTitle);

                Label aboutSubtitle = new Label();
                aboutSubtitle.Text = "Backup e installazione dei driver di terze parti";
                aboutSubtitle.Font = new Font("Segoe UI", 9F);
                aboutSubtitle.ForeColor = Muted;
                aboutSubtitle.BackColor = Color.Transparent;
                aboutSubtitle.AutoSize = true;
                aboutSubtitle.Location = new Point(22, 45);
                dialogHeader.Controls.Add(aboutSubtitle);

                Label author = new Label();
                author.Text = "Realizzato da Lorizio Stefano";
                author.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
                author.ForeColor = Gold;
                author.TextAlign = ContentAlignment.MiddleCenter;
                author.Location = new Point(0, 96);
                author.Size = new Size(400, 28);
                dialog.Controls.Add(author);

                Label description = new Label();
                description.Text = "Versione 1.0";
                description.Font = new Font("Segoe UI", 9F);
                description.ForeColor = Muted;
                description.TextAlign = ContentAlignment.MiddleCenter;
                description.Location = new Point(0, 126);
                description.Size = new Size(400, 22);
                dialog.Controls.Add(description);

                Button okButton = MakeButton("OK", Teal, Color.White, 100);
                okButton.Location = new Point(150, 180);
                okButton.DialogResult = DialogResult.OK;
                dialog.Controls.Add(okButton);

                dialog.AcceptButton = okButton;
                dialog.CancelButton = okButton;
                dialog.Controls.Add(dialogHeader);
                dialog.ShowDialog(this);
            }
        }

        private void ElevateButton_Click(object sender, EventArgs e)
        {
            if (Elevation.IsAdmin()) return;
            DialogResult result = MessageBox.Show(this,
                "Riavviare l'applicazione con i privilegi di amministratore?\n\nDopo il riavvio potrai salvare e installare i driver.",
                "Modalità amministratore",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (result != DialogResult.Yes) return;
            if (Elevation.RelaunchElevated("--elevated")) Close();
            else MessageBox.Show(this, "Riavvio non riuscito. Avvia manualmente l'app come amministratore.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void Grid_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (grid.Columns[e.ColumnIndex] is DataGridViewCheckBoxColumn)
            {
                grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
                UpdateCountLabel();
            }
        }

        private void Grid_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            if (grid.IsCurrentCellDirty) grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
        }

        private void Grid_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            UpdateCountLabel();
        }

        private void Grid_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            DriverInfo driver = grid.Rows[e.RowIndex].DataBoundItem as DriverInfo;
            if (driver == null) return;
            string text = "Driver: " + driver.Published + "\n";
            text += "INF originale: " + driver.Original + "\n";
            text += "Produttore: " + driver.Provider + "\n";
            text += "Classe: " + driver.ClassName + "\n";
            text += "GUID classe: " + driver.ClassGuid + "\n";
            text += "Versione: " + driver.Version + "\n";
            text += "Firmatario: " + driver.Signer;
            MessageBox.Show(this, text, "Dettagli driver", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private async void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F5 && !busy) await RefreshDriversAsync();
            if (e.Control && e.KeyCode == Keys.E && !busy) CsvButton_Click(sender, EventArgs.Empty);
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (busy)
            {
                e.Cancel = true;
                MessageBox.Show(this, "Attendi il completamento dell'operazione in corso.", "Operazione in corso", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
    }
}
