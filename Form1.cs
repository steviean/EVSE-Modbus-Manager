using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO.Ports;
using System.Linq;
using System.Windows.Forms;

namespace EvseManager
{
    public partial class Form1 : Form
    {
        private ComboBox cmbPort = null!;
        private NumericUpDown numSlave = null!;
        private CheckBox chkAutoRead = null!;
        private System.Windows.Forms.Timer pollTimer = null!;

        // Status-Karten Elemente (Links)
        private Label lblStateBanner = null!;
        private Label lblVal1001 = null!, lblVal1003 = null!, lblVal1005 = null!, lblVal1006 = null!, lblVal1007 = null!;
        private NumericUpDown numLive1000 = null!;

        // Einstellungs-Felder (Rechts: Register -> NumericUpDown)
        private readonly Dictionary<ushort, NumericUpDown> _editInputs = new();
        private TextBox txtLog = null!;

        public Form1()
        {
            InitializeComponent();
            BuildModernUi();
            RefreshPorts();
        }

        private void BuildModernUi()
        {
            Text = "EVSE-WB Modbus Manager";
            Size = new Size(980, 660);
            MinimumSize = new Size(900, 600);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            BackColor = Color.FromArgb(244, 246, 249);
            this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

            // --- 1. Obere Werkzeugleiste ---
            var topBar = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Color.White, Padding = new Padding(12, 10, 12, 10) };

            var lblPort = new Label { Text = "COM-Port:", AutoSize = true, Location = new Point(15, 18), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            cmbPort = new ComboBox { Location = new Point(92, 14), Width = 105, DropDownStyle = ComboBoxStyle.DropDownList };

            var btnRefresh = new Button { Text = "↻", Location = new Point(203, 13), Width = 32, Height = 28, FlatStyle = FlatStyle.System };
            btnRefresh.Click += (s, e) => RefreshPorts();

            var lblSlave = new Label { Text = "Slave-ID:", AutoSize = true, Location = new Point(255, 18), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            numSlave = new NumericUpDown { Location = new Point(322, 15), Width = 58, Minimum = 1, Maximum = 247, Value = 1 };

            var btnRead = new Button
            {
                Text = "Jetzt auslesen",
                Location = new Point(405, 12),
                Width = 150,
                Height = 31,
                BackColor = Color.FromArgb(0, 120, 215),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            btnRead.FlatAppearance.BorderSize = 0;
            btnRead.Click += (s, e) => ReadAll();

            chkAutoRead = new CheckBox { Text = "Live-Überwachung (alle 2 Sek.)", AutoSize = true, Location = new Point(575, 18) };
            chkAutoRead.CheckedChanged += (s, e) => pollTimer.Enabled = chkAutoRead.Checked;

            topBar.Controls.AddRange(new Control[] { lblPort, cmbPort, btnRefresh, lblSlave, numSlave, btnRead, chkAutoRead });

            // --- 2. Hauptbereich (2 Spalten) ---
            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(12)
            };
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));

            // LINKE SPALTE: Live-Status & Steuerung
            var grpLive = new GroupBox
            {
                Text = "  Live-Status & Steuerung (Register 1000–1007)  ",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Padding = new Padding(12)
            };

            lblStateBanner = new Label
            {
                Text = "Status: Noch nicht ausgelesen",
                Dock = DockStyle.Top,
                Height = 46,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(226, 232, 240),
                ForeColor = Color.FromArgb(51, 65, 85),
                Font = new Font("Segoe UI", 11f, FontStyle.Bold)
            };

            var livePanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4, 15, 4, 4), Font = new Font("Segoe UI", 9.5f, FontStyle.Regular) };

            lblVal1001 = AddStatusRow(livePanel, "Ausgegebener Ladestrom (1001):", "-", 10);
            lblVal1003 = AddStatusRow(livePanel, "PP-Kabel-Limit (1003):", "-", 42);
            lblVal1005 = AddStatusRow(livePanel, "Firmware-Version (1005):", "-", 74);
            lblVal1006 = AddStatusRow(livePanel, "Hardware-Typ (1006):", "-", 106);
            lblVal1007 = AddStatusRow(livePanel, "Fehlerstatus (1007):", "-", 138);

            // Live-Ladestrom setzen (Reg 1000)
            var sep = new Label { BorderStyle = BorderStyle.Fixed3D, Height = 2, Width = 360, Location = new Point(5, 182) };
            var lblSet1000 = new Label { Text = "Live Soll-Ladestrom (Reg. 1000, in A):", AutoSize = true, Location = new Point(5, 200), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            numLive1000 = new NumericUpDown { Location = new Point(5, 226), Width = 90, Minimum = 0, Maximum = 32, Value = 0 };

            var btnSet1000 = new Button
            {
                Text = "Live-Strom setzen",
                Location = new Point(108, 224),
                Width = 145,
                Height = 29,
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnSet1000.FlatAppearance.BorderSize = 0;
            btnSet1000.Click += (s, e) => WriteRegister(1000, (ushort)numLive1000.Value, "Live Soll-Ladestrom");

            var lblHint1000 = new Label
            {
                Text = "Hinweis: 0 = Laden stoppen, 6–32 A = aktiv.\nWird bei Neustart durch Register 2000 ersetzt.",
                AutoSize = true,
                ForeColor = Color.DimGray,
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(5, 262)
            };

            livePanel.Controls.AddRange(new Control[] { sep, lblSet1000, numLive1000, btnSet1000, lblHint1000 });
            grpLive.Controls.Add(livePanel);
            grpLive.Controls.Add(lblStateBanner);

            // RECHTE SPALTE: Dauerhafte Konfiguration (EEPROM)
            var grpConfig = new GroupBox
            {
                Text = "  Dauerhafte Konfiguration (EEPROM, Register 2000–2007)  ",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Padding = new Padding(12)
            };

            var cfgPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Regular) };

            AddConfigRow(cfgPanel, 2000, "Notfall-Ladestrom (Boot)", "Ampere nach Neustart (0 oder 6–32 A)", 0, 32, 12);
            AddConfigRow(cfgPanel, 2007, "Max. hardcodierter Strom", "0 = PP-Widerstand, 6–32 = Fix in A", 0, 32, 68);
            AddConfigRow(cfgPanel, 2002, "Minimaler Ladestrom", "Untergrenze in Ampere (Standard: 6)", 5, 16, 124);
            AddConfigRow(cfgPanel, 2001, "Modbus Slave-ID", "Bus-Adresse 1–247 (Standard: 1)", 1, 247, 180);
            AddConfigRow(cfgPanel, 2003, "Analog-Eingang Modus", "0 = Aus (Modbus), 1 = Aktiv", 0, 1, 236);
            AddConfigRow(cfgPanel, 2004, "Konfigurations-Bits", "Bitmaske (Standard: 0)", 0, 65535, 292);

            grpConfig.Controls.Add(cfgPanel);

            mainLayout.Controls.Add(grpLive, 0, 0);
            mainLayout.Controls.Add(grpConfig, 1, 0);

            // --- 3. Log-Zeile unten ---
            txtLog = new TextBox
            {
                Dock = DockStyle.Bottom,
                Height = 95,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(24, 24, 27),
                ForeColor = Color.FromArgb(134, 239, 172),
                Font = new Font("Consolas", 9f)
            };

            pollTimer = new System.Windows.Forms.Timer { Interval = 2000 };
            pollTimer.Tick += (s, e) => ReadAll(silent: true);

            Controls.Add(mainLayout);
            Controls.Add(topBar);
            Controls.Add(txtLog);
        }

        private Label AddStatusRow(Panel parent, string title, string initialVal, int y)
        {
            var lblTitle = new Label { Text = title, AutoSize = true, Location = new Point(5, y), ForeColor = Color.FromArgb(71, 85, 105) };
            var lblVal = new Label { Text = initialVal, AutoSize = true, Location = new Point(235, y), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            parent.Controls.Add(lblTitle);
            parent.Controls.Add(lblVal);
            return lblVal;
        }

        private void AddConfigRow(Panel parent, ushort reg, string title, string hint, int min, int max, int y)
        {
            var lblTitle = new Label { Text = $"[{reg}] {title}", AutoSize = true, Location = new Point(8, y), Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            var lblHint = new Label { Text = hint, AutoSize = true, Location = new Point(8, y + 20), ForeColor = Color.DimGray, Font = new Font("Segoe UI", 8.5f) };

            var num = new NumericUpDown { Location = new Point(275, y + 6), Width = 80, Minimum = min, Maximum = max };
            _editInputs[reg] = num;

            var btn = new Button
            {
                Text = "Speichern",
                Location = new Point(368, y + 4),
Width = 95,
Height = 28,
BackColor = Color.FromArgb(241, 245, 249),
FlatStyle = FlatStyle.Flat
};
btn.Click += (s, e) => WriteRegister(reg, (ushort)num.Value, title);
parent.Controls.AddRange(new Control[] { lblTitle, lblHint, num, btn });
}
private void RefreshPorts()
{
var ports = SerialPort.GetPortNames().OrderBy(p => p).ToArray();
cmbPort.Items.Clear();
cmbPort.Items.AddRange(ports);
if (ports.Contains("COM10")) cmbPort.SelectedItem = "COM10";
else if (ports.Length > 0) cmbPort.SelectedIndex = 0;
Log($"Gefundene COM-Ports: {string.Join(", ", ports)}");
}
private void Log(string msg) => txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {msg}{Environment.NewLine}");
private void ReadAll(bool silent = false)
{
if (cmbPort.SelectedItem == null) return;
string port = cmbPort.SelectedItem.ToString()!;
byte slave = (byte)numSlave.Value;
try
{
using var mb = new ModbusRtu(port);
ushort[] r1000 = mb.ReadHoldingRegisters(slave, 1000, 8);
ushort[] r2000 = mb.ReadHoldingRegisters(slave, 2000, 8);
// Live-Status auswerten
if (!numLive1000.Focused) numLive1000.Value = Math.Clamp((int)r1000[0], 0, 32);
lblVal1001.Text = $"{r1000[1]} A";
lblVal1003.Text = r1000[3] == 0 ? "Kein Kabel / 0 A" : $"{r1000[3]} A";
lblVal1005.Text = $"v{r1000[5]}";
lblVal1006.Text = r1000[6] == 3 ? "EVSE-WB (3)" : $"Typ {r1000[6]}";
lblVal1007.Text = r1000[7] == 0 ? "0 (OK – Kein Fehler)" : $"Code {r1000[7]} (Fehler!)";
lblVal1007.ForeColor = r1000[7] == 0 ? Color.DarkGreen : Color.Red;
UpdateStateBanner(r1000[2], r1000[7]);
// Konfigurationsfelder befüllen (nur wenn Benutzer gerade nicht darin tippt)
foreach (var kv in _editInputs)
{
int idx = kv.Key - 2000;
if (idx >= 0 && idx < r2000.Length && !kv.Value.Focused)
{
kv.Value.Value = Math.Clamp((int)r2000[idx], (int)kv.Value.Minimum, (int)kv.Value.Maximum);
}
}
if (!silent) Log($"EVSE auf {port} (Slave {slave}) erfolgreich ausgelesen.");
}
catch (Exception ex)
{
pollTimer.Stop();
chkAutoRead.Checked = false;
Log($"FEHLER: {ex.Message}");
if (!silent) MessageBox.Show(ex.Message, "Modbus-Fehler", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
}
private void UpdateStateBanner(ushort cpState, ushort errCode)
{
if (errCode != 0 || cpState == 4)
{
lblStateBanner.Text = $"STATUS: FEHLER (CP={cpState}, Err={errCode})";
lblStateBanner.BackColor = Color.FromArgb(254, 226, 226);
lblStateBanner.ForeColor = Color.FromArgb(185, 28, 28);
return;
}
switch (cpState)
{
case 1:
lblStateBanner.Text = "STATUS: BEREIT (Kein Fahrzeug)";
lblStateBanner.BackColor = Color.FromArgb(224, 242, 254);
lblStateBanner.ForeColor = Color.FromArgb(3, 105, 161);
break;
case 2:
lblStateBanner.Text = "STATUS: FAHRZEUG VERBUNDEN";
lblStateBanner.BackColor = Color.FromArgb(254, 249, 195);
lblStateBanner.ForeColor = Color.FromArgb(161, 98, 7);
break;
case 3:
lblStateBanner.Text = "STATUS: LÄDT AKTIV";
lblStateBanner.BackColor = Color.FromArgb(220, 252, 231);
lblStateBanner.ForeColor = Color.FromArgb(21, 128, 61);
break;
default:
lblStateBanner.Text = $"STATUS: UNBEKANNT ({cpState})";
lblStateBanner.BackColor = Color.FromArgb(226, 232, 240);
lblStateBanner.ForeColor = Color.FromArgb(51, 65, 85);
break;
}
}

private void WriteRegister(ushort addr, ushort val, string name)
{
if ((addr == 1000 || addr == 2000 || addr == 2007) && val > 16)
{
var ok = MessageBox.Show(
$"Du möchtest [{addr}] {name} auf {val} A setzen (> 11 kW).\n" +
"Sind Zuleitung, Sicherung und Schütze für 22 kW ausgelegt?",
"Sicherheitshinweis", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
if (ok != DialogResult.Yes) return;
}

if (cmbPort.SelectedItem == null) return;
try
{
	using (var mb = new ModbusRtu(cmbPort.SelectedItem.ToString()!))
{
mb.WriteSingleRegister((byte)numSlave.Value, addr, val);
}
Log($"[{addr}] {name} erfolgreich auf {val} gespeichert.");
System.Threading.Thread.Sleep(150);
ReadAll();
}
catch (Exception ex)
{
Log($"FEHLER beim Schreiben [{addr}]: {ex.Message}");
MessageBox.Show(ex.Message, "Modbus-Fehler", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
}
}
}