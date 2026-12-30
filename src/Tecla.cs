// A caixinha da Tecla Mágica: o atalho (Ctrl+Alt+T, trocável na Central) abre, Enter guarda, Tab muda o destino, Esc sai.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Tecla Mágica")]
[assembly: System.Reflection.AssemblyVersion("0.4.0.0")]

static class Win {
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint tecla);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll")] public static extern void keybd_event(byte tecla, byte scan, uint modo, IntPtr extra);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    [DllImport("shell32.dll")] public static extern int SHQueryUserNotificationState(out int estado);
    // Jogo ou programa em tela cheia: não vale disputar a placa de vídeo com ele.
    public static bool TelaCheia() { int e; return SHQueryUserNotificationState(out e) == 0 && (e == 2 || e == 3 || e == 4); }
}

static class Atalho {
    public const Keys PADRAO = Keys.Control | Keys.Alt | Keys.T;
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint c, uint t);
    public static Keys Atual = Ler();
    public static string Nome { get { return Texto(Atual); } }
    static Keys Ler() { Keys k; return Enum.TryParse(Config.Atual.atalho, out k) && Recusa(k) == null ? k : PADRAO; }
    public static uint Mods(Keys k) { return ((k & Keys.Alt) != 0 ? 1u : 0) | ((k & Keys.Control) != 0 ? 2u : 0) | ((k & Keys.Shift) != 0 ? 4u : 0); }
    public static bool SoModificador(Keys k) { k &= Keys.KeyCode; return k == Keys.None || k == Keys.ControlKey || k == Keys.ShiftKey || k == Keys.Menu || k == Keys.LWin || k == Keys.RWin; }
    // null quando serve; senão, o motivo.
    public static string Recusa(Keys k) {
        var t = k & Keys.KeyCode; uint m = Mods(k); bool f = t >= Keys.F1 && t <= Keys.F24;
        if (SoModificador(k)) return "Falta uma tecla além de Ctrl, Alt ou Shift";
        if (k == (Keys.Alt | Keys.F4) || k == (Keys.Control | Keys.Alt | Keys.Delete)) return Texto(k) + " é do Windows";
        if (t >= Keys.F13 && f) return null;                                  // teclas extras de teclado e mouse: servem sozinhas
        if ((m & 3) == 0) return "Use Ctrl ou Alt junto, senão a tecla para de funcionar nos outros programas";
        if ((m == 1 || m == 2) && !f && t != Keys.Space) return Texto(k) + " é usado por outros programas. Junte mais uma: Ctrl, Alt ou Shift";
        return null;
    }
    public static string Texto(Keys k) {
        var t = k & Keys.KeyCode; string n = t.ToString(); uint c = MapVirtualKey((uint)t, 2) & 0x7FFF;
        if (t == Keys.Space) n = "Espaço"; else if (t >= Keys.NumPad0 && t <= Keys.NumPad9) n = "Num " + (t - Keys.NumPad0); else if (c > 32) n = ((char)c).ToString().ToUpper();
        return ((k & Keys.Control) != 0 ? "Ctrl+" : "") + ((k & Keys.Alt) != 0 ? "Alt+" : "") + ((k & Keys.Shift) != 0 ? "Shift+" : "") + n;
    }
}

class Janela : Form {
    internal static readonly Color FUNDO = Color.FromArgb(30, 35, 42), TINTA = Color.FromArgb(240, 242, 245), APAGADO = Color.FromArgb(150, 160, 172), AMARELO = Color.FromArgb(255, 213, 61), ERRO = Color.FromArgb(255, 150, 135), FICHA = Color.FromArgb(48, 56, 66);
    readonly TextBox caixa = new TextBox();
    readonly System.Windows.Forms.Timer pausa = new System.Windows.Forms.Timer { Interval = 350 }, some = new System.Windows.Forms.Timer { Interval = 1100 };
    readonly Rectangle[] fichas = new Rectangle[Destino.Chaves.Length];
    readonly Font fFicha, fDica, fAviso;
    readonly float z;
    int destino, pedido; bool escolheu, semIA; string aviso, erro, estado = "";
    public bool AtalhoOk { get; private set; }
    public event Action Guardou, PediuCentral, TrocouAtalho;

    public Janela() {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None;
        BackColor = FUNDO; Text = "Tecla Mágica"; DoubleBuffered = true;
        using (var g = CreateGraphics()) z = g.DpiX / 96f;
        Size = new Size(P(640), P(176));
        fFicha = new Font("Segoe UI Semibold", 13 * z, GraphicsUnit.Pixel); fDica = new Font("Segoe UI", 12 * z, GraphicsUnit.Pixel); fAviso = new Font("Segoe UI Semibold", 18 * z, GraphicsUnit.Pixel);
        caixa.Multiline = true; caixa.BorderStyle = BorderStyle.None; caixa.BackColor = FUNDO; caixa.ForeColor = TINTA; caixa.MaxLength = 600; caixa.AccessibleName = "O que você quer guardar";
        caixa.Font = new Font("Segoe UI", 19 * z, GraphicsUnit.Pixel); caixa.SetBounds(P(22), P(20), P(596), P(56)); Controls.Add(caixa);
        caixa.TextChanged += (s, e) => Mudou();
        pausa.Tick += (s, e) => { pausa.Stop(); PerguntarIA(); };
        some.Tick += (s, e) => { some.Stop(); Hide(); };
        Deactivate += (s, e) => { if (caixa.Text.Trim().Length == 0) Hide(); };
        int x = P(22); for (int i = 0; i < fichas.Length; i++) { int l = TextRenderer.MeasureText(Destino.Nomes[i], fFicha).Width + P(20); fichas[i] = new Rectangle(x, P(102), l, P(30)); x += l + P(8); }
    }
    int P(float v) { return (int)Math.Round(v * z); }
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80; c.ClassStyle |= 0x20000; return c; } }   // fora do Alt+Tab, com sombra
    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        int redondo = 2; try { Win.DwmSetWindowAttribute(Handle, 33, ref redondo, 4); } catch { }
        if (!Config.Teste) AtalhoOk = Registrar(Atalho.Atual);
    }
    bool Registrar(Keys k) { return Config.Teste || Win.RegisterHotKey(Handle, 1, 0x4000 | Atalho.Mods(k), (uint)(k & Keys.KeyCode)); }
    // Devolve null se trocou; senão, o motivo, e o atalho antigo continua valendo.
    public string TrocarAtalho(Keys k) {
        string r = Atalho.Recusa(k); if (r != null) return r;
        var antes = Atalho.Atual; Win.UnregisterHotKey(Handle, 1);
        if (!Registrar(k)) { AtalhoOk = Registrar(antes); return "Outro programa já usa " + Atalho.Texto(k); }
        try { Config.SalvarAtalho(k.ToString()); } catch (Exception e) { Win.UnregisterHotKey(Handle, 1); AtalhoOk = Registrar(antes); return "Não consegui salvar: " + e.Message; }
        Atalho.Atual = k; AtalhoOk = true; if (TrocouAtalho != null) TrocouAtalho(); return null;
    }
    protected override void OnHandleDestroyed(EventArgs e) { Win.UnregisterHotKey(Handle, 1); base.OnHandleDestroyed(e); }
    protected override void WndProc(ref Message m) { if (m.Msg == 0x312) { if (Visible && aviso == null) Hide(); else Abrir(); } base.WndProc(ref m); }

    public void Abrir() {
        some.Stop();
        semIA = Win.TelaCheia();                       // antes de aparecer, senão mede a si mesma
        if (aviso != null || caixa.Text.Trim().Length == 0) Limpar();
        var a = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(a.X + (a.Width - Width) / 2, a.Y + (a.Height - Height) / 3);
        Show(); Win.SetForegroundWindow(Handle); Activate(); caixa.Focus();
        if (!semIA) Task.Run((Action)Ollama.Aquecer);
    }
    void Limpar() { aviso = erro = null; escolheu = false; destino = 0; estado = ""; pedido++; caixa.Visible = true; caixa.Clear(); Invalidate(); }

    void Mudou() {
        erro = null; pedido++; pausa.Stop();
        if (!escolheu) {
            destino = Destino.Palpite(caixa.Text); estado = "";
            if (!semIA && caixa.Text.Trim().Length > 3) pausa.Start();
        }
        Invalidate();
    }
    async void PerguntarIA() {
        int meu = ++pedido; string t = caixa.Text.Trim();
        estado = "IA lendo"; Invalidate();
        int r = await Task.Run(() => Ollama.Classificar(t));
        if (meu != pedido || escolheu || aviso != null) return;   // o texto mudou, ou a pessoa já decidiu
        if (r >= 0) destino = r;
        estado = r >= 0 ? "IA conferiu" : "sem IA"; Invalidate();
    }
    void Escolher(int i) { destino = (i + fichas.Length) % fichas.Length; escolheu = true; estado = ""; pausa.Stop(); Invalidate(); }

    protected override bool ProcessCmdKey(ref Message m, Keys k) {
        if (aviso != null) { some.Stop(); Hide(); return true; }
        if (k == Keys.Tab) { Escolher(destino + 1); return true; }
        if (k == (Keys.Shift | Keys.Tab)) { Escolher(destino - 1); return true; }
        if (k == Keys.Escape) { caixa.Clear(); Hide(); return true; }
        if (k == Keys.Enter) { Salvar(); return true; }
        if (k == (Keys.Control | Keys.H)) { Hide(); if (PediuCentral != null) PediuCentral(); return true; }
        return base.ProcessCmdKey(ref m, k);
    }
    void Salvar() {
        if (caixa.Text.Trim().Length == 0) { Hide(); return; }
        pausa.Stop(); pedido++;
        try { aviso = Guardar.Em(destino, caixa.Text, DateTime.Now); caixa.Visible = false; some.Start(); if (Guardou != null) Guardou(); }
        catch (Exception e) { erro = "Não guardei: " + e.Message; }     // o texto continua na caixa
        Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);
        for (int i = 0; i < fichas.Length; i++) if (aviso == null && fichas[i].Contains(e.Location)) Escolher(i);
        caixa.Focus();
    }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        if (aviso != null) { TextRenderer.DrawText(g, aviso, fAviso, ClientRectangle, AMARELO, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); return; }
        using (var p = new Pen(FICHA)) g.DrawLine(p, P(22), P(88), Width - P(22), P(88));
        for (int i = 0; i < fichas.Length; i++) {
            Ficha(g, fichas[i], Destino.Nomes[i], i == destino, fFicha);
        }
        TextRenderer.DrawText(g, char.ToUpper(Destino.Onde[destino][0]) + Destino.Onde[destino].Substring(1), fDica, new Rectangle(P(22), P(142), Width - P(44), P(20)), APAGADO, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        int ini = fichas[fichas.Length - 1].Right + P(10);
        string dica = erro ?? (estado.Length > 0 ? estado + "  ·  " : "") + "Tab muda  ·  Enter guarda";
        TextRenderer.DrawText(g, dica, fDica, new Rectangle(ini, P(102), Width - P(22) - ini, P(30)), erro != null ? ERRO : APAGADO, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }
    internal static void Ficha(Graphics g, Rectangle r, string nome, bool ativa, Font f) {
        using (var c = new GraphicsPath()) using (var b = new SolidBrush(ativa ? AMARELO : FICHA)) {
            int d = r.Height; c.AddArc(r.X, r.Y, d, d, 90, 180); c.AddArc(r.Right - d, r.Y, d, d, 270, 180); c.CloseFigure(); g.FillPath(b, c);
        }
        TextRenderer.DrawText(g, nome, f, r, ativa ? FUNDO : TINTA, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
    // Só para os testes: mostra um estado e devolve a imagem.
    public Bitmap Foto(string texto, int d, string dica, string av) {
        caixa.Text = texto; pausa.Stop(); destino = d; estado = dica; aviso = av; caixa.Visible = av == null;
        var b = new Bitmap(Width, Height); DrawToBitmap(b, new Rectangle(Point.Empty, Size)); return b;
    }
}

static class Programa {
    const string RUN = @"Software\Microsoft\Windows\CurrentVersion\Run", NOME = "TeclaMagica";
    static bool AbreSozinha() { using (var k = Registry.CurrentUser.OpenSubKey(RUN)) return k != null && k.GetValue(NOME) != null; }
    static void AbrirSozinha(bool sim) { using (var k = Registry.CurrentUser.CreateSubKey(RUN)) if (sim) k.SetValue(NOME, "\"" + Application.ExecutablePath + "\" --silencioso"); else k.DeleteValue(NOME, false); }

    [STAThread] static void Main(string[] args) {
        bool nova; string marca = "TeclaMagica" + (Config.Teste ? ".teste" : "");
        using (var trava = new Mutex(true, marca, out nova))
        using (var chamado = new EventWaitHandle(false, EventResetMode.AutoReset, marca + ".abrir"))
        using (var anotar = new EventWaitHandle(false, EventResetMode.AutoReset, marca + ".anotar")) {
            bool soAnotar = args.Contains("--anotar");                                   // botão do PhoneBox: vai direto para a caixinha
            if (!nova) { Win.AllowSetForegroundWindow(-1); (soAnotar ? anotar : chamado).Set(); return; }      // já está rodando: abre a Central ou a caixinha
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            var j = new Janela(); var h = j.Handle;                                      // cria a janela escondida, para o atalho funcionar
            Icon ico; try { ico = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { ico = SystemIcons.Application; }
            var menu = new ContextMenuStrip(); var icone = new NotifyIcon { Icon = ico, Text = "Tecla Mágica (" + Atalho.Nome + ")", ContextMenuStrip = menu, Visible = true };
            Central central = null;
            Action abrirCentral = () => {
                if (central == null || central.IsDisposed) { central = new Central(j.Abrir, j.TrocarAtalho, ico); central.Show(); }
                if (central.WindowState == FormWindowState.Minimized) central.WindowState = FormWindowState.Normal;
                Win.SetForegroundWindow(central.Handle); central.Activate();
            };
            j.PediuCentral += abrirCentral;
            j.TrocouAtalho += () => icone.Text = "Tecla Mágica (" + Atalho.Nome + ")";
            j.Guardou += () => { if (central != null && !central.IsDisposed) central.Atualizar(); };
            menu.Opening += (s, e) => {
                e.Cancel = false; menu.Items.Clear();
                menu.Items.Add("Abrir a Central", null, (a, b) => abrirCentral());
                menu.Items.Add("Nova anotação\t" + Atalho.Nome, null, (a, b) => j.Abrir());
                menu.Items.Add(new ToolStripMenuItem("Abrir com o Windows", null, (a, b) => AbrirSozinha(!AbreSozinha())) { Checked = AbreSozinha() });
                menu.Items.Add("Fechar", null, (a, b) => { icone.Visible = false; Application.Exit(); });
            };
            icone.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) abrirCentral(); };
            ThreadPool.RegisterWaitForSingleObject(chamado, (o, x) => { try { j.BeginInvoke(abrirCentral); } catch (InvalidOperationException) { } }, null, -1, false);
            // Quem chama é outro programa em segundo plano; um toque de Alt faz o Windows aceitar o foco na caixinha.
            Action abrirCaixa = () => { Win.keybd_event(0x12, 0, 0, IntPtr.Zero); Win.keybd_event(0x12, 0, 2, IntPtr.Zero); j.Abrir(); };
            ThreadPool.RegisterWaitForSingleObject(anotar, (o, x) => { try { j.BeginInvoke(abrirCaixa); } catch (InvalidOperationException) { } }, null, -1, false);
            if (!j.AtalhoOk && !Config.Teste) icone.ShowBalloonTip(6000, "Tecla Mágica", "Outro programa já usa " + Atalho.Nome + ". Troque o atalho na Central, em Para onde vai?", ToolTipIcon.Warning);
            if (soAnotar) j.BeginInvoke(abrirCaixa); else if (!args.Contains("--silencioso")) j.BeginInvoke(abrirCentral);
            Application.Run(); GC.KeepAlive(trava); GC.KeepAlive(h);
        }
    }
}
