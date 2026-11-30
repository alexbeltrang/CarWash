using System;
using System.Drawing;
using System.Windows.Forms;
using CarWash.Presentacion;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        using var form = new FormularioPrueba();
        form.BackColor = Color.FromArgb(8, 35, 64);

        var panel = new Panel { BackColor = Color.FromArgb(15, 76, 129) };
        var label = new Label { BackColor = Color.Transparent, ForeColor = Color.White };
        var paleBlueLabel = new Label
        {
            BackColor = Color.Transparent,
            ForeColor = Color.FromArgb(200, 220, 240)
        };
        var lightGrayLabel = new Label
        {
            BackColor = Color.Transparent,
            ForeColor = Color.FromArgb(210, 210, 210)
        };
        var checkBox = new CheckBox { BackColor = Color.Transparent, ForeColor = Color.White };
        var textBox = new TextBox { BorderStyle = BorderStyle.None };
        var button = new Button
        {
            BackColor = Color.FromArgb(31, 111, 178),
            ForeColor = Color.White
        };
        var transparentButton = new Button
        {
            BackColor = Color.Transparent,
            ForeColor = Color.White
        };
        var warning = new Label
        {
            BackColor = Color.FromArgb(255, 193, 7),
            ForeColor = Color.White
        };
        panel.Controls.Add(label);
        panel.Controls.Add(paleBlueLabel);
        panel.Controls.Add(lightGrayLabel);
        panel.Controls.Add(checkBox);
        panel.Controls.Add(textBox);
        panel.Controls.Add(button);
        panel.Controls.Add(transparentButton);
        panel.Controls.Add(warning);
        form.Controls.Add(panel);

        _ = form.Handle;
        form.RaiseLoad();
        Application.DoEvents();

        Verify(form.BackColor == Color.FromArgb(245, 247, 250), "form background becomes light");
        Verify(panel.BackColor == Color.White, "blue panel becomes white");
        Verify(label.ForeColor == Color.FromArgb(35, 49, 63), "white label on blue surface becomes dark");
        Verify(paleBlueLabel.ForeColor == Color.FromArgb(35, 49, 63), "pale blue label becomes dark");
        Verify(lightGrayLabel.ForeColor == Color.FromArgb(35, 49, 63), "light gray label becomes dark");
        Verify(checkBox.ForeColor == Color.FromArgb(35, 49, 63), "checkbox text on blue surface becomes dark");
        Verify(textBox.BorderStyle == BorderStyle.FixedSingle, "borderless text box gets a visible outline");
        Verify(button.BackColor == Color.FromArgb(31, 111, 178), "semantic action button keeps its color");
        Verify(button.ForeColor == Color.White, "semantic action text keeps its color");
        Verify(transparentButton.ForeColor == Color.FromArgb(35, 49, 63),
            "transparent button text on blue surface becomes dark");
        Verify(warning.ForeColor == Color.White, "text on semantic warning color is preserved");

        var dynamicPanel = new Panel { BackColor = Color.FromArgb(20, 90, 150) };
        panel.Controls.Add(dynamicPanel);
        Verify(dynamicPanel.BackColor == Color.White, "dynamically added blue panel becomes white");

        var grid = new DataGridView();
        grid.BorderStyle = BorderStyle.None;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(15, 76, 129);
        form.Controls.Add(grid);
        Verify(grid.BorderStyle == BorderStyle.FixedSingle, "borderless table gets a visible outline");
        Verify(grid.ColumnHeadersDefaultCellStyle.BackColor == Color.FromArgb(232, 238, 245),
            "blue table header becomes light");

        Console.WriteLine("14 form-theme checks passed.");
        return 0;
    }

    private static void Verify(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException("Failed: " + description);
    }

    private sealed class FormularioPrueba : FormularioConTema
    {
        public void RaiseLoad() => base.OnLoad(EventArgs.Empty);
    }
}
