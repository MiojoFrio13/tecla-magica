// Rodar com testar.cmd. Usa uma pasta temporária: não encosta no cofre nem no Mural.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

static class Testes {
    static int falhas;
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    static void Tecla(Control c, int k) { PostMessage(c.Handle, 0x100, (IntPtr)k, IntPtr.Zero); Application.DoEvents(); }
    static void Ok(string nome, bool certo) { Console.WriteLine((certo ? "ok    " : "FALHA ") + nome); if (!certo) falhas++; }

    [STAThread] static int Main(string[] args) {
        Console.OutputEncoding = Encoding.UTF8;
        if (!Config.Teste) { Console.WriteLine("Defina TECLA_TESTE antes."); return 2; }
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException); Application.EnableVisualStyles();
        Ok("Central aguenta abrir, filtrar, buscar e mudar de tamanho", Estresse.Rodar() == 0);
        var q = new DateTime(2026, 12, 22, 19, 5, 0);

        Ok("cria a secao quando falta", Guardar.Inserir("# Dia\n\ntexto\n", "- x") == "# Dia\n\ntexto\n\n## Capturas\n- x\n");
        Ok("acrescenta depois da ultima captura", Guardar.Inserir("## Capturas\n- a\n", "- b") == "## Capturas\n- a\n- b\n");
        Ok("nao invade a secao seguinte", Guardar.Inserir("## Capturas\n- a\n\n## Feito com IA\n- z\n", "- b") == "## Capturas\n- a\n- b\n\n## Feito com IA\n- z\n");
        Ok("respeita CRLF", Guardar.Inserir("## Capturas\r\n- a\r\n\r\n## Z\r\n", "- b") == "## Capturas\r\n- a\r\n- b\r\n\r\n## Z\r\n");
        Ok("secao vazia", Guardar.Inserir("## Capturas\n\n## Z\n", "- b") == "## Capturas\n- b\n\n## Z\n");
        Ok("texto de duas linhas fica no mesmo item", Guardar.Inserir("## Capturas\n", "- a\r\nb") == "## Capturas\n- a\n  b\n");

        Ok("palpite mural", Destino.Palpite("comprar pilha") == 0);
        Ok("palpite ideia", Destino.Palpite("Ideia: app de ônibus") == 1);
        Ok("palpite aprendizado", Destino.Palpite("hoje entendi inflação") == 2);
        Ok("palpite acontecimento", Destino.Palpite("fui na academia") == 3);

        Directory.CreateDirectory(Config.Atual.Diario); Directory.CreateDirectory(Path.GetDirectoryName(Config.Atual.Modelo));
        File.WriteAllText(Config.Atual.Modelo, "---\ndata: {{date}}\n---\n# {{date}}\n");
        Guardar.Em(1, " não perder acentuação ", q); Guardar.Em(2, "segunda", q);
        string arq = Path.Combine(Config.Atual.Diario, "2026-12-22.md");
        Ok("diario novo pelo modelo, com duas capturas", File.ReadAllText(arq) == "---\ndata: 2026-12-22\n---\n# 2026-12-22\n\n## Capturas\n- 19:05 #ideia não perder acentuação\n- 19:05 #aprendizado segunda\n");
        Ok("sem BOM nem sobra de arquivo temporario", File.ReadAllBytes(arq)[0] == (byte)'-' && Directory.GetFiles(Config.Atual.Diario).Length == 1);
        Guardar.Em(0, "recado de teste ção", q);
        var fila = Directory.GetFiles(Config.Fila);
        Ok("recado na fila do Mural", fila.Length == 1 && fila[0].EndsWith(".txt") && File.ReadAllText(fila[0]) == "recado de teste ção");

        var h = Historico.Ler();
        Ok("historico junta Mural e diario", h.Count == 3 && h.Count(i => i.Tipo == "mural") == 1 && h.Any(i => i.Tipo == "ideia" && i.Texto == "não perder acentuação" && i.Quando == q));
        var dd = Historico.DoDiario("## Notas\n- 10:00 #ideia fora\n## Capturas\n- 09:05 #importante a\n  b\nsolto\n  c\n- 99:99 #x ruim\n\n## Feito com IA\n- 11:00 #ideia fora\n", q.Date, "x");
        Ok("le so a secao Capturas, com linha continuada", dd.Count == 1 && dd[0].Texto == "a\nb" && dd[0].Tipo == "importante");
        Ok("busca sem acento, em qualquer ordem", Historico.Contem("Prova de Cálculo dia 14", "calculo prova") && !Historico.Contem("prova", "dentista"));

        Ok("atalho padrao", Atalho.Nome == "Ctrl+Alt+T");
        Ok("recusa o que atrapalha outros programas", Atalho.Recusa(Keys.T) != null && Atalho.Recusa(Keys.Control | Keys.C) != null && Atalho.Recusa(Keys.Shift | Keys.A) != null && Atalho.Recusa(Keys.Alt | Keys.F4) != null && Atalho.Recusa(Keys.Control | Keys.ControlKey) != null);
        Ok("aceita os bons", Atalho.Recusa(Keys.Control | Keys.Shift | Keys.Q) == null && Atalho.Recusa(Keys.Control | Keys.Space) == null && Atalho.Recusa(Keys.F13) == null && Atalho.Recusa(Keys.Alt | Keys.F2) == null);
        string cfg = Path.Combine(Environment.GetEnvironmentVariable("TECLA_TESTE"), "config.json"); File.WriteAllText(cfg, "{\"modelo\":\"meu\"}");
        using (var j = new Janela()) using (var c = new Central(() => { }, j.TrocarAtalho, null)) {
            var h1 = j.Handle; c.Capturar(Keys.Control | Keys.ControlKey); c.Capturar(Keys.Control | Keys.C); bool igual = Atalho.Nome == "Ctrl+Alt+T";
            c.Capturar(Keys.Control | Keys.Shift | Keys.D1); Keys lido; string g = File.ReadAllText(cfg);
            Ok("troca, salva e preserva o resto da config", igual && Atalho.Nome == "Ctrl+Shift+1" && g.Contains("\"modelo\":\"meu\"") && Enum.TryParse(Config.Atual.atalho, out lido) && lido == Atalho.Atual);
            c.Capturar(Atalho.PADRAO);
        }

        string fotos = args.Length > 0 ? args[0] : null;
        using (var j = new Janela()) {     // fora da tela, com teclas de verdade: digita, Tab duas vezes, Enter
            j.Location = new Point(-4000, -4000); j.Show(); var c = j.Controls[0];
            c.Text = "comprar caderno"; Tecla(c, 0x09); Tecla(c, 0x09); Tecla(c, 0x0D);
            string dia = Path.Combine(Config.Atual.Diario, DateTime.Now.ToString("yyyy-MM-dd") + ".md");
            Ok("Tab troca o destino e Enter guarda", File.Exists(dia) && File.ReadAllText(dia).Contains("#aprendizado comprar caderno"));
            Ok("a caixa vira confirmacao", !c.Visible);
        }
        if (fotos != null) using (var j = new Janela()) {
            j.Location = new Point(-4000, -4000); j.Show();
            j.Foto("prova de cálculo dia 14, levar calculadora", 0, "IA conferiu", null).Save(Path.Combine(fotos, "caixa.png"), ImageFormat.Png);
            j.Foto("", 0, "", "Colado no Mural").Save(Path.Combine(fotos, "aviso.png"), ImageFormat.Png);
        }

        if (fotos != null) {
            var n = DateTime.Now; Guardar.Em(0, "prova de cálculo dia 14, levar calculadora", n); Guardar.Em(1, "e se o mural tivesse um modo foco, que esconde tudo menos o recado do dia e a agenda das próximas horas? Dá para ligar pelo painel & desligar sozinho no fim do dia.", n.AddMinutes(-9)); Guardar.Em(3, "bati meu recorde no supino", n.AddDays(-1)); Guardar.Em(2, "a Selic alta encarece o crédito", n.AddDays(-4));
            using (var c = new Central(() => { }, k => null, null)) {
                c.StartPosition = FormStartPosition.Manual; c.Location = new Point(-4000, -4000); c.Show(); c.WindowState = FormWindowState.Normal; c.Atualizar(); var l = c.Controls.OfType<ListBox>().First();
                var fim = DateTime.Now.AddSeconds(2); while (DateTime.Now < fim) { Application.DoEvents(); System.Threading.Thread.Sleep(20); }
                l.SelectedIndex = 2; Application.DoEvents();
                using (var b = new Bitmap(c.Width, c.Height)) { c.DrawToBitmap(b, new Rectangle(Point.Empty, c.Size)); b.Save(Path.Combine(fotos, "central.png"), ImageFormat.Png); }
            }
        }
        if (args.Length > 1) {     // com o Ollama ligado: mede acerto e tempo
            string[] frases = { "0 comprar pilha e pão amanhã", "0 prova de cálculo dia 14", "0 ligar pro dentista", "0 pagar o boleto da internet até sexta", "0 devolver o livro da biblioteca", "0 reunião com o orientador quinta 15h", "0 não esquecer o carregador",
                "1 app que mostra ônibus atrasado", "1 e se o mural tivesse um modo foco?", "1 fazer um jogo de adivinhar o ano pelo gráfico", "1 dava pra ligar o tablet como painel de botões",
                "2 hoje entendi o que é custo de oportunidade", "2 derivada é a taxa de variação instantânea", "2 a Selic alta encarece o crédito", "2 Ctrl+K no VS Code abre o atalho de comentário",
                "3 o Pedro me contou que vai mudar de curso", "3 bati meu recorde no supino hoje", "3 cheguei atrasado porque o metrô parou", "3 almocei com a minha avó", "3 perdi a ranqueada por causa da internet" };
            int certo = 0, rapido = 0; long soma = 0; Ollama.Aquecer();
            foreach (string f in frases) {
                string t = f.Substring(2); int e = f[0] - '0'; var s = Stopwatch.StartNew(); int r = Ollama.Classificar(t); soma += s.ElapsedMilliseconds;
                if (r == e) certo++; else Console.WriteLine("  IA errou: " + t + " -> " + (r < 0 ? "nada" : Destino.Chaves[r]));
                if (Destino.Palpite(t) == e) rapido++;
            }
            Console.WriteLine(Config.Atual.modelo + ": IA " + certo + "/" + frases.Length + ", palpite sem IA " + rapido + "/" + frases.Length + ", media " + soma / frases.Length + " ms");
        }
        Console.WriteLine(falhas == 0 ? "TUDO CERTO" : falhas + " FALHA(S)"); return falhas;
    }
}
