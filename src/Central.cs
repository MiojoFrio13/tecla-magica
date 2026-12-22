// A Central: histórico do que foi guardado, com busca e filtro. Só lê o cofre; para editar, abre o Obsidian.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

class Item { public DateTime Quando; public string Tipo, Texto, Arquivo; }

static class Historico {
    // O diário já é o registro das capturas dele. Só os recados do Mural precisam de um registro próprio.
    public static void AnotarMural(string texto, DateTime agora) {
        Directory.CreateDirectory(Path.GetDirectoryName(Config.Registro));
        var d = new Dictionary<string, string>(); d["quando"] = agora.ToString("s", CultureInfo.InvariantCulture); d["texto"] = texto;
        File.AppendAllText(Config.Registro, new JavaScriptSerializer().Serialize(d) + "\n", new UTF8Encoding(false));
    }
    public static List<Item> Ler() {
        var l = new List<Item>();
        if (File.Exists(Config.Registro)) foreach (string s in File.ReadAllLines(Config.Registro)) try {
            var d = new JavaScriptSerializer().Deserialize<Dictionary<string, string>>(s);
            l.Add(new Item { Quando = DateTime.Parse(d["quando"], CultureInfo.InvariantCulture), Tipo = "mural", Texto = d["texto"] });
        } catch { }     // uma linha estragada não esconde o resto
        if (Directory.Exists(Config.Atual.Diario)) foreach (string a in Directory.GetFiles(Config.Atual.Diario, "????-??-??.md")) try {
            DateTime dia; if (DateTime.TryParseExact(Path.GetFileNameWithoutExtension(a), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dia)) l.AddRange(DoDiario(File.ReadAllText(a), dia, a));
        } catch (IOException) { }
        return l.OrderByDescending(i => i.Quando).ToList();
    }
    public static List<Item> DoDiario(string doc, DateTime dia, string arq) {
        var l = new List<Item>(); bool dentro = false; Item ultimo = null;
        foreach (string s in doc.Replace("\r\n", "\n").Split('\n')) {
            if (Regex.IsMatch(s, @"^#{1,2} ")) { dentro = s.TrimEnd() == "## Capturas"; ultimo = null; continue; }
            if (!dentro) continue;
            var m = Regex.Match(s, @"^- ([01]\d|2[0-3]):([0-5]\d) #(\S+) (.*)$");
            if (m.Success) { ultimo = new Item { Quando = dia.AddHours(int.Parse(m.Groups[1].Value)).AddMinutes(int.Parse(m.Groups[2].Value)), Tipo = m.Groups[3].Value.ToLowerInvariant(), Texto = m.Groups[4].Value.Trim(), Arquivo = arq }; l.Add(ultimo); }
            else if (ultimo != null && s.StartsWith("  ") && s.Trim().Length > 0) ultimo.Texto += "\n" + s.Trim();
            else ultimo = null;
        }
        return l;
    }
    // Busca sem ligar para acento nem maiúscula.
    public static bool Contem(string texto, string busca) {
        return busca.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).All(p => CultureInfo.InvariantCulture.CompareInfo.IndexOf(texto, p, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0);
    }
}

class Central : Form {
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, string l);
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string a, string b);
    class Lista : ListBox { public Lista() { DrawMode = DrawMode.OwnerDrawVariable; BorderStyle = BorderStyle.None; IntegralHeight = false; } }
    class Topo : Panel { public Topo() { DoubleBuffered = true; ResizeRedraw = true; } }

    static readonly CultureInfo BR = CultureInfo.GetCultureInfo("pt-BR");
    readonly Lista lista = new Lista(); readonly Topo topo = new Topo(); readonly Panel pe = new Panel(); readonly TextBox busca = new TextBox(); readonly Label situacao = new Label();
    readonly Button nova, copiar, obsidian, colar;
    readonly Rectangle[] fichas = new Rectangle[Destino.Chaves.Length + 1]; Rectangle fichaGuia; readonly Panel guia = new Panel(); bool naGuia, ouvindo; Label passo1; Button trocar; readonly Func<Keys, string> trocarAtalho;
    readonly Font fTexto, fFicha, fDia, fPeq; readonly float z;
    List<Item> tudo = new List<Item>(); int filtro, largura; bool pronta, montando;

    public Central(Action novaAnotacao, Func<Keys, string> trocarAtalho, Icon icone) {
        this.trocarAtalho = trocarAtalho;
        Text = "Tecla Mágica"; if (icone != null) Icon = icone; AutoScaleMode = AutoScaleMode.None; BackColor = Janela.FUNDO; ForeColor = Janela.TINTA; KeyPreview = true;
        using (var g = CreateGraphics()) z = g.DpiX / 96f;
        ClientSize = new Size(P(780), P(620)); MinimumSize = new Size(P(700), P(400)); StartPosition = FormStartPosition.CenterScreen;
        fTexto = new Font("Segoe UI", 15 * z, GraphicsUnit.Pixel); fFicha = new Font("Segoe UI Semibold", 13 * z, GraphicsUnit.Pixel); fDia = new Font("Segoe UI Semibold", 14 * z, GraphicsUnit.Pixel); fPeq = new Font("Segoe UI", 12 * z, GraphicsUnit.Pixel);

        topo.Dock = DockStyle.Top; topo.Height = P(112); pe.Dock = DockStyle.Bottom; pe.Height = P(56);
        busca.BorderStyle = BorderStyle.None; busca.BackColor = Janela.FICHA; busca.ForeColor = Janela.TINTA; busca.Font = fTexto; busca.AccessibleName = "Buscar"; topo.Controls.Add(busca);
        topo.Paint += (s, e) => PintarTopo(e.Graphics);
        topo.Resize += (s, e) => busca.SetBounds(P(36), P(27), topo.Width - P(72), P(22));
        topo.MouseDown += (s, e) => { Arrumar(); if (fichaGuia.Contains(e.Location)) { VerGuia(true); return; } for (int i = 0; i < fichas.Length; i++) if (fichas[i].Contains(e.Location)) { filtro = i; VerGuia(false); Mostrar(); } };
        busca.TextChanged += (s, e) => { VerGuia(false); Mostrar(); };
        busca.HandleCreated += (s, e) => SendMessage(busca.Handle, 0x1501, (IntPtr)1, "Buscar no que você guardou");

        lista.Dock = DockStyle.Fill; lista.BackColor = Janela.FUNDO; lista.Font = fTexto; lista.AccessibleName = "Histórico";
        lista.MeasureItem += Medir; lista.DrawItem += Pintar; lista.SelectedIndexChanged += (s, e) => Botoes();
        lista.HandleCreated += (s, e) => SetWindowTheme(lista.Handle, "DarkMode_Explorer", null);
        lista.SizeChanged += (s, e) => { if (lista.ClientSize.Width != largura) Mostrar(); };

        nova = Botao(pe, "Nova anotação", novaAnotacao); nova.BackColor = Janela.AMARELO; nova.ForeColor = Janela.FUNDO;
        copiar = Botao(pe, "Copiar", () => { var i = Atual(); if (i != null) Clipboard.SetText(i.Texto); });
        obsidian = Botao(pe, "Abrir no Obsidian", () => { var i = Atual(); if (i != null && i.Arquivo != null) NoObsidian(i.Arquivo); });
        colar = Botao(pe, "Colar no Mural", () => { var i = Atual(); if (i != null) { Guardar.Em(0, i.Texto, DateTime.Now); Atualizar(); } });
        situacao.Font = fPeq; situacao.ForeColor = Janela.APAGADO; situacao.TextAlign = ContentAlignment.MiddleLeft; situacao.AutoEllipsis = true; pe.Controls.Add(situacao);
        pe.Resize += (s, e) => { int x = pe.Width - P(22); foreach (var b in new[] { nova, colar, obsidian, copiar }) { x -= b.Width; b.Location = new Point(x, P(12)); x -= P(8); } situacao.SetBounds(P(22), P(12), Math.Max(0, x - P(22)), P(32)); };

        MontarGuia(); Controls.Add(guia); Controls.Add(lista); Controls.Add(topo); Controls.Add(pe);
        // Só preenche depois de aberta: linhas postas enquanto a lista nasce entram duas vezes no Windows.
        Shown += (s, e) => { pronta = true; Atualizar(); };
        Deactivate += (s, e) => Ouvir(false);
        Activated += (s, e) => { if (pronta) Atualizar(); };
        KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) { if (busca.TextLength > 0) busca.Clear(); else Close(); e.SuppressKeyPress = true; } else if (e.Control && e.KeyCode == Keys.C && lista.Focused) copiar.PerformClick(); };
    }
    int P(float v) { return (int)Math.Round(v * z); }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); int sim = 1; try { Win.DwmSetWindowAttribute(Handle, 20, ref sim, 4); } catch { } }
    Button Botao(Control dono, string t, Action a) {
        var b = new Button { Text = t, Font = fFicha, FlatStyle = FlatStyle.Flat, BackColor = Janela.FICHA, ForeColor = Janela.TINTA, Height = P(32), Width = TextRenderer.MeasureText(t, fFicha).Width + P(24) };
        b.FlatAppearance.BorderSize = 0; dono.Controls.Add(b);
        b.Click += (s, e) => { try { a(); } catch (Exception x) { situacao.Text = "Não deu: " + x.Message; } };
        return b;
    }
    Item Atual() { return lista.SelectedItem as Item; }
    void Botoes() { var i = naGuia ? null : Atual(); copiar.Visible = colar.Visible = i != null; obsidian.Visible = i != null && i.Arquivo != null; }

    /* ---- aba "Para onde vai?" ---- */
    void Ouvir(bool sim) {
        ouvindo = sim; trocar.Text = sim ? "Cancelar" : "Trocar atalho";
        passo1.Text = sim ? "Aperte agora as teclas do novo atalho. Esc cancela." : "1.  Aperte " + Atalho.Nome + " em qualquer lugar e escreva."; passo1.ForeColor = sim ? Janela.AMARELO : Janela.TINTA;
        if (sim) situacao.Text = "Se nada acontecer, outro programa já usa essas teclas";
    }
    public void Capturar(Keys k) {
        if (Atalho.SoModificador(k)) return;            // ainda segurando Ctrl, Alt ou Shift
        if (k == Keys.Escape) { Ouvir(false); situacao.Text = "Continua " + Atalho.Nome; return; }
        string motivo = trocarAtalho(k);
        if (motivo == null) { Ouvir(false); situacao.Text = "Pronto. O atalho agora é " + Atalho.Nome; } else situacao.Text = motivo;
    }
    protected override bool ProcessCmdKey(ref Message m, Keys k) { if (!ouvindo) return base.ProcessCmdKey(ref m, k); Capturar(k); return true; }
    void VerGuia(bool sim) { if (naGuia == sim) return; Ouvir(false); naGuia = sim; guia.Visible = sim; lista.Visible = !sim; Botoes(); topo.Invalidate(); }
    static void NoObsidian(string arq) { Process.Start("obsidian://open?path=" + Uri.EscapeDataString(arq)); }
    static void AbrirDiario() {
        string hoje = Path.Combine(Config.Atual.Diario, DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".md");
        if (File.Exists(hoje)) NoObsidian(hoje); else Process.Start(Config.Atual.Diario);     // o diário de hoje nasce na primeira anotação
    }
    static void AbrirMural() {
        string exe = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "mural", "Mural.exe"));
        if (!File.Exists(exe)) throw new FileNotFoundException("não achei o Mural em " + exe);
        Process.Start(exe);
    }
    int Escrito(string t, Font f, Color c, int x, int y, int l) {
        var a = TextRenderer.MeasureText(t, f, new Size(P(l), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
        guia.Controls.Add(new Label { Text = t, Font = f, ForeColor = c, UseMnemonic = false, Location = new Point(P(x), y), Size = new Size(P(l), a + P(2)) }); return y + a;
    }
    void MontarGuia() {
        guia.Dock = DockStyle.Fill; guia.AutoScroll = true; guia.Visible = false; guia.BackColor = Janela.FUNDO; guia.HandleCreated += (s, e) => SetWindowTheme(guia.Handle, "DarkMode_Explorer", null);
        int y = Escrito("Como usar", fDia, Janela.AMARELO, 22, P(8), 600) + P(6);
        trocar = Botao(guia, "Trocar atalho", () => Ouvir(!ouvindo)); trocar.Location = new Point(P(590), y - P(4));
        y = Escrito("1.  Aperte " + Atalho.Nome + " em qualquer lugar e escreva.", fTexto, Janela.TINTA, 22, y, 560) + P(3); passo1 = (Label)guia.Controls[guia.Controls.Count - 1];
        y = Escrito("2.  O tipo em amarelo é para onde vai. Errou? Tab troca.", fTexto, Janela.TINTA, 22, y, 640) + P(3);
        y = Escrito("3.  Enter guarda. Esc cancela.", fTexto, Janela.TINTA, 22, y, 640) + P(14);
        y = Escrito("Para onde vai cada tipo", fDia, Janela.AMARELO, 22, y, 600) + P(8);
        for (int i = 0; i < Destino.Chaves.Length; i++) {
            string o = Destino.Onde[i]; Escrito(Destino.Nomes[i], fFicha, Janela.TINTA, 22, y + P(1), 90);
            var b = Botao(guia, i == 0 ? "Abrir o Mural" : "Abrir o diário", i == 0 ? (Action)AbrirMural : AbrirDiario); b.Location = new Point(P(590), y);
            int f = Escrito(char.ToUpper(o[0], BR) + o.Substring(1), fTexto, Janela.TINTA, 116, y, 466);
            y = Escrito("Exemplo: " + Destino.Exemplos[i], fPeq, Janela.APAGADO, 116, f + P(2), 466) + P(10);
        }
        y = Escrito("E depois?", fDia, Janela.AMARELO, 22, y + P(4), 600) + P(6);
        y = Escrito("Tudo que passa pela tecla aparece no histórico. O que está no diário fica guardado até você pedir ao Claude para organizar a semana no Obsidian.", fTexto, Janela.TINTA, 22, y, 640) + P(8);
        y = Escrito("Pasta do diário: " + Config.Atual.Diario, fPeq, Janela.APAGADO, 22, y, 640) + P(12);
    }

    public async void Atualizar() {
        try { tudo = Historico.Ler(); } catch (Exception e) { situacao.Text = "Não consegui ler o histórico: " + e.Message; return; }
        Mostrar();
        bool ia = await Task.Run(() => Ollama.Ligado()); if (IsDisposed) return;
        situacao.Text = (ia ? "IA ligada" : "IA desligada, só palpite") + "  ·  " + (Process.GetProcessesByName("Mural").Length > 0 ? "Mural aberto" : "Mural fechado");
    }
    bool Passa(Item i, int f) { return (f == 0 || i.Tipo == Destino.Chaves[f - 1]) && Historico.Contem(i.Texto, busca.Text); }
    void Mostrar() {
        if (!pronta || montando) return;
        montando = true;      // a barra de rolagem muda a largura e chamaria isto de novo no meio
        try { Montar(); if (lista.ClientSize.Width != largura) Montar(); } finally { montando = false; }
    }
    void Montar() {
        var antes = Atual(); largura = lista.ClientSize.Width; DateTime dia = DateTime.MinValue; object volta = null;
        lista.BeginUpdate(); lista.Items.Clear();
        foreach (var i in tudo.Where(x => Passa(x, filtro))) {
            if (i.Quando.Date != dia) { dia = i.Quando.Date; lista.Items.Add(Dia(dia)); }
            lista.Items.Add(i); if (antes != null && i.Quando == antes.Quando && i.Texto == antes.Texto) volta = i;
        }
        if (lista.Items.Count == 0) lista.Items.Add(tudo.Count == 0 ? "Nada guardado ainda. Aperte " + Atalho.Nome + " e escreva algo." : "Nada encontrado com essa busca e esse filtro.");
        lista.SelectedItem = volta; lista.EndUpdate(); Botoes(); topo.Invalidate();
    }
    static string Dia(DateTime d) {
        if (d == DateTime.Today) return "Hoje"; if (d == DateTime.Today.AddDays(-1)) return "Ontem";
        string s = d.ToString(d.Year == DateTime.Today.Year ? "dddd, d 'de' MMMM" : "d 'de' MMMM 'de' yyyy", BR); return char.ToUpper(s[0], BR) + s.Substring(1);
    }
    void PintarTopo(Graphics g) {
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var b = new SolidBrush(Janela.FICHA)) g.FillRectangle(b, P(22), P(18), topo.Width - P(44), P(38));
        Arrumar();
        for (int i = 0; i < fichas.Length; i++) Janela.Ficha(g, fichas[i], Rotulo(i), i == filtro && !naGuia, fFicha);
        Janela.Ficha(g, fichaGuia, "Para onde vai?", naGuia, fFicha);
    }
    string Rotulo(int i) { return (i == 0 ? "Tudo" : Destino.Nomes[i - 1]) + "  " + tudo.Count(t => Passa(t, i)); }
    void Arrumar() {
        int x = P(22);
        for (int i = 0; i < fichas.Length; i++) { fichas[i] = new Rectangle(x, P(70), TextRenderer.MeasureText(Rotulo(i), fFicha).Width + P(20), P(30)); x += fichas[i].Width + P(8); }
        int w = TextRenderer.MeasureText("Para onde vai?", fFicha).Width + P(20); fichaGuia = new Rectangle(topo.Width - P(22) - w, P(70), w, P(30));
    }
    const TextFormatFlags QUEBRA = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;
    Rectangle AreaTexto(Rectangle r) { return new Rectangle(r.X + P(190), r.Y + P(8), r.Width - P(212), r.Height - P(16)); }
    void Medir(object s, MeasureItemEventArgs e) {
        var i = lista.Items[e.Index] as Item;
        // O Windows limita cada linha da lista a 255 pixels.
        e.ItemHeight = i == null ? P(42) : Math.Min(255, TextRenderer.MeasureText(e.Graphics, i.Texto, fTexto, new Size(AreaTexto(new Rectangle(0, 0, largura, 100)).Width, int.MaxValue), QUEBRA).Height + P(18));
    }
    void Pintar(object s, DrawItemEventArgs e) {
        if (e.Index < 0) return; var g = e.Graphics; var r = e.Bounds; var i = lista.Items[e.Index] as Item; bool sel = i != null && (e.State & DrawItemState.Selected) != 0;
        using (var b = new SolidBrush(sel ? Janela.FICHA : Janela.FUNDO)) g.FillRectangle(b, r);
        if (i == null) { TextRenderer.DrawText(g, (string)lista.Items[e.Index], fDia, new Rectangle(r.X + P(22), r.Y + P(12), r.Width - P(44), P(24)), Janela.AMARELO, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix); return; }
        int t = Array.IndexOf(Destino.Chaves, i.Tipo); string nome = t >= 0 ? Destino.Nomes[t] : char.ToUpper(i.Tipo[0], BR) + i.Tipo.Substring(1);
        TextRenderer.DrawText(g, i.Quando.ToString("HH:mm"), fPeq, new Rectangle(r.X + P(22), r.Y + P(9), P(50), P(20)), Janela.APAGADO, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(g, nome, fFicha, new Rectangle(r.X + P(76), r.Y + P(9), P(108), P(20)), Janela.APAGADO, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(g, i.Texto, fTexto, AreaTexto(r), Janela.TINTA, QUEBRA | TextFormatFlags.EndEllipsis);
    }
}
