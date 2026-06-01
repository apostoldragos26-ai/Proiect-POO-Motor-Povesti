using System;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using Story.Model;
using Story.Persistence;

namespace Story.Editor.WinForms
{
    public class EditorForm : Form
    {
        private StoryDefinition _story;
        private readonly Dictionary<string, string> _imageMap = new Dictionary<string, string>();
        private ArchiveRepository _repository;

        private TreeView _treeView;
        private PropertyGrid _propertyGrid;
        private SplitContainer _splitContainer;

        public EditorForm()
        {
            _story = new StoryDefinition { Title = "Noua Poveste", StartBlock = "start" };
            _story.Blocks.Add(new StoryBlock { Id = "start", Text = "Acesta este primul bloc." });
            _repository = new ArchiveRepository();

            InitializeProgrammaticUI();
            RefreshTree();
        }

        private void InitializeProgrammaticUI()
        {
            this.Text = "Motor Povești Interactive";
            this.Size = new Size(1200, 800);
            this.StartPosition = FormStartPosition.CenterScreen;

            var mainMenu = new MenuStrip();

            var openItem = new ToolStripMenuItem("Deschide din ZIP...");
            openItem.Click += OnOpenZipClicked;

            var saveItem = new ToolStripMenuItem("Salvează și Publică în ZIP...");
            saveItem.Click += OnSaveToZipClicked;

            mainMenu.Items.AddRange(new ToolStripItem[] { openItem, saveItem });
            this.Controls.Add(mainMenu);
            this.MainMenuStrip = mainMenu;

            _splitContainer = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterDistance = 400 };
            this.Controls.Add(_splitContainer);
            _splitContainer.BringToFront();

            _treeView = new TreeView { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10), HideSelection = false };

            var contextMenu = new ContextMenuStrip();
            contextMenu.Opening += (s, e) => BuildContextMenu(contextMenu);
            _treeView.ContextMenuStrip = contextMenu;

            _treeView.AfterSelect += (s, e) => _propertyGrid.SelectedObject = e.Node?.Tag;

            _splitContainer.Panel1.Controls.Add(_treeView);

            _propertyGrid = new PropertyGrid { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10) };
            _splitContainer.Panel2.Controls.Add(_propertyGrid);
        }

        private void OnOpenZipClicked(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog { Filter = "Arhivă Poveste (*.zip)|*.zip" })
            {
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        _story = _repository.LoadStoryPackage(ofd.FileName);
                        _imageMap.Clear(); 
                        RefreshTree();
                        MessageBox.Show("Poveste deschisă cu succes pentru editare!");
                    }
                    catch (Exception ex) { MessageBox.Show("Eroare la citire: " + ex.Message); }
                }
            }
        }

        private void BuildContextMenu(ContextMenuStrip menu)
        {
            menu.Items.Clear();
            var node = _treeView.SelectedNode;
            if (node == null) return;

            if (node.Tag is StoryDefinition)
            {
                menu.Items.Add("Adaugă Proprietate de Stare", null, (s, e) => { _story.Properties.Add(new StatePropertyDefinition { Key = "noua.prop" }); RefreshTree(); });
                menu.Items.Add("Adaugă Bloc Narativ", null, (s, e) => { _story.Blocks.Add(new StoryBlock { Id = "nou.bloc" }); RefreshTree(); });
            }
            else if (node.Tag is StoryBlock block)
            {
                menu.Items.Add("Adaugă Decizie", null, (s, e) => { if (block.Decisions == null) block.Decisions = new List<DecisionDefinition>(); block.Decisions.Add(new DecisionDefinition { Text = "Opțiune Nouă" }); RefreshTree(); });
                menu.Items.Add("Setează Imagine Fundal...", null, (s, e) => AtaseazaImagine(cale => block.BackgroundImage = cale));
                menu.Items.Add("-");
                menu.Items.Add("Șterge Bloc", null, (s, e) => { _story.Blocks.Remove(block); RefreshTree(); });
            }
            else if (node.Tag is DecisionDefinition dec)
            {
                menu.Items.Add("Adaugă Efect", null, (s, e) => { if (dec.Effects == null) dec.Effects = new List<EffectDefinition>(); dec.Effects.Add(new EffectDefinition { Property = "player.life", Value = -10 }); RefreshTree(); });
                menu.Items.Add("Setează Iconiță...", null, (s, e) => AtaseazaImagine(cale => dec.Icon = cale));
                menu.Items.Add("-");
                menu.Items.Add("Adaugă Condiție Simplă", null, (s, e) => { dec.Condition = new ComparisonNode { Property = "player.life", Operator = ">", Value = 0 }; RefreshTree(); });
                menu.Items.Add("Adaugă Condiție AND", null, (s, e) => { dec.Condition = new AndNode(); RefreshTree(); });
                menu.Items.Add("Adaugă Condiție OR", null, (s, e) => { dec.Condition = new OrNode(); RefreshTree(); });
                menu.Items.Add("-");
                menu.Items.Add("Șterge Decizie", null, (s, e) => { StergeDecizieDinModel(dec); RefreshTree(); });
            }
            else if (node.Tag is AndNode or OrNode)
            {
                var condList = node.Tag is AndNode a ? a.Conditions : ((OrNode)node.Tag).Conditions;
                menu.Items.Add("Adaugă sub-condiție", null, (s, e) => { condList.Add(new ComparisonNode { Property = "player.life", Operator = ">", Value = 0 }); RefreshTree(); });
            }
            else if (node.Tag is StatePropertyDefinition prop)
                menu.Items.Add("Șterge Proprietate", null, (s, e) => { _story.Properties.Remove(prop); RefreshTree(); });
            else if (node.Tag is EffectDefinition ef)
                menu.Items.Add("Șterge Efect", null, (s, e) => { StergeEfectDinModel(ef); RefreshTree(); });
            else if (node.Tag is ConditionNode c && !(c is AndNode) && !(c is OrNode))
                menu.Items.Add("Șterge Condiție (Apasă pe părinte și schimbă logic)");
        }

        private void AtaseazaImagine(Action<string> onImageSelected)
        {
            using (OpenFileDialog ofd = new OpenFileDialog { Filter = "Imagini|*.png;*.jpg;*.jpeg" })
            {
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    string safeName = "images/" + Path.GetFileName(ofd.FileName);
                    _imageMap[safeName] = ofd.FileName;
                    onImageSelected(safeName);
                    RefreshTree();
                }
            }
        }

        private void StergeDecizieDinModel(DecisionDefinition target)
        {
            foreach (var b in _story.Blocks)
                if (b.Decisions != null && b.Decisions.Contains(target)) { b.Decisions.Remove(target); break; }
        }

        private void StergeEfectDinModel(EffectDefinition target)
        {
            foreach (var b in _story.Blocks)
                if (b.Decisions != null)
                    foreach (var d in b.Decisions)
                        if (d.Effects != null && d.Effects.Contains(target)) { d.Effects.Remove(target); return; }
        }

        private void RefreshTree()
        {
            _treeView.Nodes.Clear();
            TreeNode rootNode = new TreeNode(_story.Title) { Tag = _story };

            TreeNode propsNode = new TreeNode("Proprietăți de Stare (Click Dreapta)") { Tag = _story };
            if (_story.Properties != null)
            {
                foreach (var prop in _story.Properties)
                    propsNode.Nodes.Add(new TreeNode($"Proprietate: {prop.Key}") { Tag = prop });
            }
            rootNode.Nodes.Add(propsNode);

            TreeNode blocksNode = new TreeNode("Blocuri Narative (Click Dreapta)") { Tag = _story };
            if (_story.Blocks != null)
            {
                foreach (var block in _story.Blocks)
                {
                    TreeNode blockItemNode = new TreeNode($"Bloc: {block.Id}") { Tag = block };
                    if (block.Decisions != null)
                    {
                        foreach (var dec in block.Decisions)
                        {
                            TreeNode decNode = new TreeNode($"Decizie: {dec.Text}") { Tag = dec };
                            if (dec.Condition != null) AdaugaNodConditie(decNode, dec.Condition);
                            if (dec.Effects != null)
                                foreach (var effect in dec.Effects)
                                    decNode.Nodes.Add(new TreeNode($"Efect: {effect.Type} pe {effect.Property} ({effect.Value})") { Tag = effect });
                            blockItemNode.Nodes.Add(decNode);
                        }
                    }
                    blocksNode.Nodes.Add(blockItemNode);
                }
            }
            rootNode.Nodes.Add(blocksNode);
            _treeView.Nodes.Add(rootNode);
            _treeView.ExpandAll();
        }

        private void AdaugaNodConditie(TreeNode parentNode, ConditionNode cond)
        {
            if (cond is ComparisonNode c) parentNode.Nodes.Add(new TreeNode($"Condiție: {c.Property} {c.Operator} {c.Value}") { Tag = c });
            else if (cond is AndNode andN)
            {
                var andTree = new TreeNode("AND (Click Dreapta pt. sub-condiție)") { Tag = andN };
                foreach (var child in andN.Conditions) AdaugaNodConditie(andTree, child);
                parentNode.Nodes.Add(andTree);
            }
            else if (cond is OrNode orN)
            {
                var orTree = new TreeNode("OR (Click Dreapta pt. sub-condiție)") { Tag = orN };
                foreach (var child in orN.Conditions) AdaugaNodConditie(orTree, child);
                parentNode.Nodes.Add(orTree);
            }
        }

        private bool ValideazaPovestea()
        {
            if (string.IsNullOrWhiteSpace(_story.Title) || string.IsNullOrWhiteSpace(_story.StartBlock)) { MessageBox.Show("Titlu sau StartBlock lipsă!"); return false; }

            var blockIds = _story.Blocks.Select(b => b.Id).ToList();
            if (blockIds.Distinct().Count() != blockIds.Count) { MessageBox.Show("Există ID-uri de blocuri duplicate!"); return false; }
            if (!blockIds.Contains(_story.StartBlock)) { MessageBox.Show("Blocul de start specificat nu există!"); return false; }

            var propKeys = _story.Properties.Select(p => p.Key).ToList();
            if (propKeys.Distinct().Count() != propKeys.Count) { MessageBox.Show("Există Chei de Proprietăți duplicate!"); return false; }

            foreach (var prop in _story.Properties)
            {
                if (prop.Min > prop.Initial || prop.Initial > prop.Max) { MessageBox.Show($"Proprietatea {prop.Key} are limite invalide (Min <= Initial <= Max)."); return false; }
                if (!string.IsNullOrEmpty(prop.OnMinBlock) && !blockIds.Contains(prop.OnMinBlock)) { MessageBox.Show($"Blocul onMinBlock '{prop.OnMinBlock}' nu există."); return false; }
                if (!string.IsNullOrEmpty(prop.OnMaxBlock) && !blockIds.Contains(prop.OnMaxBlock)) { MessageBox.Show($"Blocul onMaxBlock '{prop.OnMaxBlock}' nu există."); return false; }
            }

            foreach (var block in _story.Blocks)
            {
                if (block.Decisions != null)
                {
                    foreach (var dec in block.Decisions)
                    {
                        if (!string.IsNullOrEmpty(dec.TargetBlock) && !blockIds.Contains(dec.TargetBlock)) { MessageBox.Show($"Decizia '{dec.Text}' trimite către un bloc inexistent: {dec.TargetBlock}"); return false; }
                        if (dec.Effects != null && dec.Effects.Any(e => !propKeys.Contains(e.Property))) { MessageBox.Show($"Efect referențiază o proprietate inexistentă în decizia '{dec.Text}'"); return false; }
                    }
                }
            }
            return true;
        }

        private void OnSaveToZipClicked(object sender, EventArgs e)
        {
            if (!ValideazaPovestea()) return;
            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "Arhivă Poveste (*.zip)|*.zip" })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    ExportProjectToZip(sfd.FileName);
                    MessageBox.Show("Proiectul a fost validat și exportat cu succes!", "Succes", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void ExportProjectToZip(string outputZipPath)
        {
            if (File.Exists(outputZipPath)) File.Delete(outputZipPath);
            using (FileStream zipStream = new FileStream(outputZipPath, FileMode.Create))
            using (ZipArchive archive = new ZipArchive(zipStream, ZipArchiveMode.Create))
            {
                ZipArchiveEntry jsonEntry = archive.CreateEntry("story.json");
                using (StreamWriter writer = new StreamWriter(jsonEntry.Open()))
                {
                    var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
                    writer.Write(JsonSerializer.Serialize(_story, options));
                }
                foreach (var imageMapping in _imageMap)
                {
                    if (!File.Exists(imageMapping.Value)) continue;
                    ZipArchiveEntry imgEntry = archive.CreateEntry(imageMapping.Key);
                    using (FileStream fs = new FileStream(imageMapping.Value, FileMode.Open, FileAccess.Read))
                    using (Stream destStream = imgEntry.Open()) fs.CopyTo(destStream);
                }
            }
        }
    }
}