// Abre a Central com várias quantidades de itens e mexe em tudo. Nenhuma exceção pode escapar.
using System; using System.Collections.Generic; using System.Drawing; using System.IO; using System.Linq; using System.Reflection; using System.Runtime.InteropServices; using System.Text; using System.Windows.Forms;
static class Estresse {
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    static string passo = ""; static int total; static readonly HashSet<string> vistos = new HashSet<string>();
    static void Erro(Exception e) { string s = e.GetType().Name + ": " + e.Message.Replace("\r\n", " ") + "\n" + string.Join("\n", (e.StackTrace ?? "").Split('\n').Take(16)); total++; if (vistos.Add(s)) Console.WriteLine("ERRO em [" + passo + "] " + s + "\n"); }
    static void Roda(int ms) { var f = DateTime.Now.AddMilliseconds(ms); do { Application.DoEvents(); System.Threading.Thread.Sleep(5); } while (DateTime.Now < f); }
    static void Faz(string p, Action a) { passo = p; try { a(); Roda(60); } catch (Exception e) { Erro(e); } }
    public static int Rodar() {
        Application.ThreadException += (s, e) => Erro(e.Exception);
        Directory.CreateDirectory(Config.Atual.Diario);
        foreach (int n in new[] { 0, 1, 2, 3, 12, 60 }) {
            if (File.Exists(Config.Registro)) File.Delete(Config.Registro);
            for (int i = 0; i < n; i++) Historico.AnotarMural("recado " + i + (i % 5 == 0 ? new string('x', 30) + " texto longo que quebra a linha varias vezes para mudar a altura da linha na lista e forcar outra medida" : ""), DateTime.Now.AddHours(-9 * i));
            Central c = null; ListBox l = null; Control topo = null; TextBox b = null; string q = n + " itens: ";
            Faz(q + "abrir", () => { c = new Central(() => { }, k => null, null); c.StartPosition = FormStartPosition.Manual; c.Location = new Point(-4000, -4000); c.Show(); c.WindowState = FormWindowState.Normal; l = c.Controls.OfType<ListBox>().First(); b = c.Controls.OfType<Panel>().SelectMany(p => p.Controls.OfType<TextBox>()).First(); topo = b.Parent; });
            Faz(q + "atualizar", () => c.Atualizar());
            int nativo = 0; Faz(q + "contagem", () => { nativo = (int)SendMessage(l.Handle, 0x18B, IntPtr.Zero, IntPtr.Zero); if (nativo != l.Items.Count) throw new Exception("Windows conta " + nativo + " linhas, a lista tem " + l.Items.Count); });
            Faz(q + "clicar linha 2", () => { PostMessage(l.Handle, 0x201, (IntPtr)1, (IntPtr)((55 << 16) | 200)); PostMessage(l.Handle, 0x202, IntPtr.Zero, (IntPtr)((55 << 16) | 200)); });
            Faz(q + "atualizar com selecao", () => c.Atualizar());
            foreach (int x in new[] { 260, 150, 60 }) Faz(q + "filtro x=" + x, () => PostMessage(topo.Handle, 0x201, (IntPtr)1, (IntPtr)((85 << 16) | x)));
            for (int v = 0; v < 2; v++) { int k = v; Faz(q + "guia", () => PostMessage(topo.Handle, 0x201, (IntPtr)1, (IntPtr)((85 << 16) | (topo.Width - 60)))); Faz(q + "guia aberta", () => { if (l.Visible) throw new Exception("a guia nao abriu"); c.Size = new Size(720 + k * 90, 450 + k * 90); c.Atualizar(); }); Faz(q + "volta", () => PostMessage(topo.Handle, 0x201, (IntPtr)1, (IntPtr)((85 << 16) | 60))); Faz(q + "lista de volta", () => { if (!l.Visible) throw new Exception("a lista nao voltou"); }); }
            foreach (string t in new[] { "1", "12", "zzz", "" }) Faz(q + "busca " + t, () => b.Text = t);
            foreach (int a in new[] { 420, 900, 400, 700 }) Faz(q + "altura " + a, () => c.Size = new Size(760 + a % 7 * 20, a));
            Faz(q + "seta", () => { l.Focus(); PostMessage(l.Handle, 0x100, (IntPtr)0x28, IntPtr.Zero); PostMessage(l.Handle, 0x100, (IntPtr)0x23, IntPtr.Zero); });
            Faz(q + "busca com selecao", () => b.Text = "recado 0"); Faz(q + "limpa", () => b.Text = "");
            Faz(q + "fechar", () => c.Close());
        }
        File.Delete(Config.Registro); return total;
    }
}
