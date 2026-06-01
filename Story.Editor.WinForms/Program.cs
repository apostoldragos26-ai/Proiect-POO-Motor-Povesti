using System;
using System.Windows.Forms;

namespace Story.Editor.WinForms
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            
            ApplicationConfiguration.Initialize();

           
            Application.Run(new EditorForm());
        }
    }
}