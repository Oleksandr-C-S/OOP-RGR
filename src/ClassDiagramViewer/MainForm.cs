namespace ClassDiagramViewer;
public sealed class MainForm : Form
{
    private readonly DiagramCanvas canvas=new(); private readonly ProjectAnalyzer analyzer=new(); private readonly ToolStripStatusLabel status=new("Оберіть папку C#-проєкту"); private bool loaded;
    public MainForm()
    {
        Text="Class Diagram Viewer — РГР 16"; Width=1200;Height=800;StartPosition=FormStartPosition.CenterScreen;
        var tools=new ToolStrip(); var open=new ToolStripButton("Відкрити папку");var export=new ToolStripButton("Зберегти PNG");var reset=new ToolStripButton("Скинути масштаб");
        open.Click+=(_,_)=>OpenProject(); export.Click+=(_,_)=>Export(); reset.Click+=(_,_)=>canvas.ResetView();tools.Items.AddRange(new ToolStripItem[]{open,export,reset});
        var strip=new StatusStrip();strip.Items.Add(status);Controls.Add(canvas);Controls.Add(tools);Controls.Add(strip);
    }
    private void OpenProject()
    {
        using var dialog=new FolderBrowserDialog(); if(dialog.ShowDialog()!=DialogResult.OK)return;
        try { UseWaitCursor=true;var model=analyzer.Analyze(dialog.SelectedPath);canvas.SetModel(model);loaded=model.Classes.Count>0;status.Text=$"Типів: {model.Classes.Count}; зв'язків: {model.Links.Count}. Колесо — масштаб, ліва кнопка — переміщення."; }
        catch(Exception ex){MessageBox.Show(ex.Message,"Помилка аналізу");} finally{UseWaitCursor=false;}
    }
    private void Export()
    {
        if(!loaded){MessageBox.Show("Спочатку завантажте проєкт.");return;}
        using var dialog=new SaveFileDialog{Filter="PNG (*.png)|*.png",FileName="diagram.png"}; if(dialog.ShowDialog()!=DialogResult.OK)return;
        try{canvas.Export(dialog.FileName);status.Text="Діаграму збережено.";}catch(Exception ex){MessageBox.Show(ex.Message,"Помилка експорту");}
    }
}
