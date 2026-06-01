using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;
using Story.Model;
using Story.Engine;
using Story.Persistence;

namespace Story.Reader.WinForms
{
    public class ReaderForm : Form
    {
        private StoryDefinition _story;
        private GameState _gameState;
        private StoryEvaluator _evaluator;
        private ArchiveRepository _repository;
        private string _currentBlockId;

        
        private Label lblTitle;
        private Label lblLife;
        private Panel optionsPanel;
        private RichTextBox txtStory;
        private PictureBox pbBackground; 

        public ReaderForm()
        {
            _gameState = new GameState();
            _evaluator = new StoryEvaluator();
            _repository = new ArchiveRepository();
            InitializeProgrammaticUI();
        }

        private void InitializeProgrammaticUI()
        {
            this.Text = "Motor Povești Interactive - Player";
            this.Size = new Size(1000, 750);
            this.StartPosition = FormStartPosition.CenterScreen;

            
            var mainMenu = new MenuStrip();
            var openItem = new ToolStripMenuItem("Deschide Poveste din ZIP...");
            openItem.Click += OnOpenZipClicked;

            var restartItem = new ToolStripMenuItem("Restart");
            restartItem.Click += (s, e) => { if (_story != null) { _gameState.Initialize(_story); IncarcaBlocNarativ(_story.StartBlock); } };

            var saveStateItem = new ToolStripMenuItem("Salvează Stare...");
            saveStateItem.Click += OnSaveStateClicked;

            var loadStateItem = new ToolStripMenuItem("Încarcă Stare...");
            loadStateItem.Click += OnLoadStateClicked;

            var exitItem = new ToolStripMenuItem("Ieșire");
            exitItem.Click += (s, e) => Application.Exit();

            mainMenu.Items.AddRange(new ToolStripItem[] { openItem, restartItem, saveStateItem, loadStateItem, exitItem });
            this.Controls.Add(mainMenu);
            this.MainMenuStrip = mainMenu;

            lblTitle = new Label { Dock = DockStyle.Top, Height = 50, BackColor = Color.Black, ForeColor = Color.White, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 16, FontStyle.Bold), Text = "Nicio poveste încărcată" };
            this.Controls.Add(lblTitle);

            lblLife = new Label { Dock = DockStyle.Top, Height = 40, BackColor = Color.FromArgb(45, 45, 48), ForeColor = Color.White, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 12, FontStyle.Bold), Text = "HUD", Padding = new Padding(10, 0, 0, 0) };
            this.Controls.Add(lblLife);

            
            var splitContent = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 250 };

            pbBackground = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black };
            splitContent.Panel1.Controls.Add(pbBackground);

            txtStory = new RichTextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 12), ReadOnly = true, BackColor = Color.White, BorderStyle = BorderStyle.None, Padding = new Padding(20) };
            splitContent.Panel2.Controls.Add(txtStory);

            this.Controls.Add(splitContent);

            optionsPanel = new Panel { Dock = DockStyle.Bottom, Height = 200, BackColor = Color.LightGray, Padding = new Padding(10), AutoScroll = true };
            this.Controls.Add(optionsPanel);
            splitContent.BringToFront();
        }

        private void OnOpenZipClicked(object? sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog { Filter = "Arhivă Poveste (*.zip)|*.zip" })
            {
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        _story = _repository.LoadStoryPackage(ofd.FileName);
                        _gameState.Initialize(_story);
                        lblTitle.Text = _story.Title;
                        IncarcaBlocNarativ(_story.StartBlock);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Eroare la deschiderea poveștii: " + ex.Message, "Eroare", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void IncarcaBlocNarativ(string idBloc)
        {
            if (_story == null || _story.Blocks == null) return;

            var bloc = _story.Blocks.Find(b => b.Id == idBloc);
            if (bloc == null)
            {
                txtStory.Text = "Joc terminat sau bloc negăsit.";
                optionsPanel.Controls.Clear();
                return;
            }

            _currentBlockId = idBloc;
            txtStory.Text = bloc.Text;

            
            if (!string.IsNullOrEmpty(bloc.BackgroundImage))
                pbBackground.Image = _repository.RetrieveImageDetached(bloc.BackgroundImage);
            else
                pbBackground.Image = null;

            optionsPanel.Controls.Clear();
            int yPos = 10;
            if (bloc.Decisions != null)
            {
                foreach (var decizie in bloc.Decisions)
                {
                    
                    if (!_evaluator.EvaluateCondition(decizie.Condition, _gameState))
                        continue;

                    Button btn = new Button();
                    btn.Text = decizie.Text;
                    btn.Width = optionsPanel.Width - 40;
                    btn.Height = 50;
                    btn.Location = new Point(20, yPos);
                    btn.Font = new Font("Segoe UI", 10);
                    btn.TextAlign = ContentAlignment.MiddleCenter;
                    btn.TextImageRelation = TextImageRelation.ImageBeforeText;

                    
                    if (!string.IsNullOrEmpty(decizie.Icon))
                    {
                        var icon = _repository.RetrieveImageDetached(decizie.Icon);
                        if (icon != null) { btn.Image = new Bitmap(icon, new Size(32, 32)); }
                    }

                    btn.Click += (s, e) => OnDecisionClick(decizie);
                    optionsPanel.Controls.Add(btn);
                    yPos += 60;
                }
            }
            ActualizeazaHUD();
        }

        private void OnDecisionClick(DecisionDefinition decizie)
        {
            string forcedRedirect = _evaluator.ProcessEffects(decizie.Effects, _gameState, _story);
            ActualizeazaHUD();

            if (!string.IsNullOrEmpty(forcedRedirect)) IncarcaBlocNarativ(forcedRedirect);
            else IncarcaBlocNarativ(decizie.TargetBlock);
        }

        private void ActualizeazaHUD()
        {
            if (_story == null || _story.Properties == null) return;
            var visibleProps = _story.Properties.Where(p => p.VisibleInHud).OrderBy(p => p.HudOrder).ToList();
            List<string> hudTexts = new List<string>();
            foreach (var prop in visibleProps)
            {
                int val = _gameState.GetValue(prop.Key);
                hudTexts.Add($"{prop.HudLabel}: {val}/{prop.Max}");
            }
            lblLife.Text = string.Join("   |   ", hudTexts);
        }

        
        private void OnSaveStateClicked(object sender, EventArgs e)
        {
            if (_story == null) return;
            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "Salvare Joc (*.json)|*.json" })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    var save = new { CurrentBlock = _currentBlockId, Properties = _gameState.Properties };
                    File.WriteAllText(sfd.FileName, JsonSerializer.Serialize(save, new JsonSerializerOptions { WriteIndented = true }));
                    MessageBox.Show("Stare salvată cu succes!");
                }
            }
        }

        private void OnLoadStateClicked(object sender, EventArgs e)
        {
            if (_story == null) { MessageBox.Show("Deschideți întâi o poveste."); return; }
            using (OpenFileDialog ofd = new OpenFileDialog { Filter = "Salvare Joc (*.json)|*.json" })
            {
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        var json = File.ReadAllText(ofd.FileName);
                        var doc = JsonDocument.Parse(json);
                        string blockId = doc.RootElement.GetProperty("CurrentBlock").GetString();
                        var props = doc.RootElement.GetProperty("Properties").EnumerateObject();

                        foreach (var prop in props)
                            _gameState.SetValue(prop.Name, prop.Value.GetInt32());

                        IncarcaBlocNarativ(blockId);
                        MessageBox.Show("Stare încărcată cu succes!");
                    }
                    catch (Exception ex) { MessageBox.Show("Eroare la încărcare: " + ex.Message); }
                }
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            _repository?.Dispose();
            base.OnFormClosed(e);
        }
    }
}