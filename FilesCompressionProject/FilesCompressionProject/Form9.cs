using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FilesCompressionProject
{
    public partial class Form9 : Form
    {
        private readonly object locker = new object();
        private string archivePassword=null;
        private volatile bool cancelRequested = false;
        private string currentOutputArchiveFile = null;
        private List<string> extractedFilesSoFar = new List<string>();

        private bool isPaused = false;

        private ManualResetEventSlim pauseEvent;

        public Form9()
        {
            InitializeComponent();
            pauseEvent = new ManualResetEventSlim(true);

            btnPause.Enabled = false;
            btnCancel.Enabled = false;
        }
        public static class Prompt
        {
            public static string ShowDialog(string text, string caption)
            {
                Form prompt = new Form()
                {
                    Width = 300,
                    Height = 150,
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    Text = caption,
                    StartPosition = FormStartPosition.CenterScreen
                };
                Label textLabel = new Label() { Left = 10, Top = 10, Text = text, Width = 250 };
                System.Windows.Forms.TextBox inputBox = new System.Windows.Forms.TextBox() { Left = 10, Top = 35, Width = 250, UseSystemPasswordChar = true };
                System.Windows.Forms.Button confirmation = new System.Windows.Forms.Button() { Text = "OK", Left = 100, Width = 80, Top = 70, DialogResult = DialogResult.OK };
                confirmation.Click += (sender, e) => { prompt.Close(); };
                prompt.Controls.Add(confirmation);
                prompt.Controls.Add(textLabel);
                prompt.Controls.Add(inputBox);
                prompt.AcceptButton = confirmation;
                return prompt.ShowDialog() == DialogResult.OK ? inputBox.Text : null;
            }
        }
        class SymbolFreq
        {
            public byte Symbol;
            public int Frequency;
        }
        void BuildShannonFanoCode(List<SymbolFreq> symbols, Dictionary<byte, string> codeTable, string prefix)
        {
            if (symbols.Count == 1)
            {
                codeTable[symbols[0].Symbol] = prefix.Length > 0 ? prefix : "0";
                return;
            }

            int total = symbols.Sum(s => s.Frequency);
            int half = total / 2;

            int sum = 0;
            int splitIndex = 0;

            for (int i = 0; i < symbols.Count; i++)
            {
             /*   if (cancelRequested)
                {
                    Invoke((Action)(() =>
                    {
                        MessageBox.Show("The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                        progressBarFiles.Value = 0;
                    }));
                    return;
                }*/
                sum += symbols[i].Frequency;
                if (sum >= half)
                {
                    splitIndex = i + 1;
                    break;
                }
            }

            var left = symbols.Take(splitIndex).ToList();
            var right = symbols.Skip(splitIndex).ToList();

            BuildShannonFanoCode(left, codeTable, prefix + "0");
            BuildShannonFanoCode(right, codeTable, prefix + "1");
        }
        private class TreeNode
        {
            public byte? Symbol;
            public TreeNode Left;
            public TreeNode Right;
        }

        private TreeNode BuildDecodingTree(Dictionary<byte, string> codeTable)
        {
            TreeNode root = new TreeNode();
            foreach (var kvp in codeTable)
            {
                byte symbol = kvp.Key;
                string code = kvp.Value;
                TreeNode current = root;

                foreach (char bit in code)
                {
                    if (bit == '0')
                    {
                        if (current.Left == null)
                            current.Left = new TreeNode();
                        current = current.Left;
                    }
                    else if (bit == '1')
                    {
                        if (current.Right == null)
                            current.Right = new TreeNode();
                        current = current.Right;
                    }
                }

                current.Symbol = symbol;
            }
            return root;
        }
        private void DecodeBitsToFile(byte[] encodedBytes, int bitLength, TreeNode decodingTree, string outputFilePath)
        {
            using (FileStream fs = new FileStream(outputFilePath, FileMode.Create))
            {
                TreeNode current = decodingTree;
                int totalBits = 0;

                foreach (byte b in encodedBytes)
                {
                    for (int i = 7; i >= 0; i--)
                    {
                        if (totalBits >= bitLength) return;

                        int bit = (b >> i) & 1;
                        current = (bit == 0) ? current.Left : current.Right;

                        if (current.Symbol.HasValue)
                        {
                            fs.WriteByte(current.Symbol.Value);
                            current = decodingTree;
                        }

                        totalBits++;
                    }
                }
            }
        }

        private async void btnCompressFiles_Click(object sender, EventArgs e)
        {
            bool shouldDeleteOutputFile = false;
            OpenFileDialog ofd = new OpenFileDialog
            {
                Multiselect = true,
                Filter = "All Files (*.*)|*.*",
                Title = "Choose files to compress"
            };
            if (ofd.ShowDialog() != DialogResult.OK) 
                return;

            string[] selectedFiles = ofd.FileNames;
            if (selectedFiles.Length == 0)
            {
                MessageBox.Show("you do not choose any files to compress !", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            SaveFileDialog sfd = new SaveFileDialog
            {
                Filter = "Shannon-Fano Archive (*.sfamulti)|*.sfamulti",
                Title = "Save Archive",
                FileName = "archive.sfamulti"
            };
            if (sfd.ShowDialog() != DialogResult.OK) return;
            string outputFile = sfd.FileName;
            if (string.IsNullOrWhiteSpace(outputFile)) return;
            currentOutputArchiveFile = outputFile;

            string password = Prompt.ShowDialog("Enter Your Password :", "Password");
            if (string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Please Enter Your Password !", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            archivePassword = password;

            cancelRequested = false;
            isPaused = false;
            pauseEvent.Set();
            progressBarFiles.Value = 0;
            btnCancel.Enabled = true;
            btnPause.Enabled = true;

            await Task.Run(() =>
            {
                try
                {
                    using (BinaryWriter writer = new BinaryWriter(File.Create(outputFile)))
                    {
                        writer.Write(archivePassword.Length);
                        writer.Write(archivePassword.ToCharArray());

                        writer.Write(selectedFiles.Length);
                        int fileIndex = 0;
                        foreach (var inputFile in selectedFiles)
                        {
                            if (cancelRequested)
                            {
                                shouldDeleteOutputFile = true;
                                return;
                            }
                            pauseEvent.Wait();
                            if (cancelRequested)
                            {
                                shouldDeleteOutputFile = true;
                                return;
                            }

                            byte[] inputBytes = File.ReadAllBytes(inputFile);
                            int originalLength = inputBytes.Length;

                            if (originalLength == 0)
                            {
                                Invoke((Action)(()
                                    => MessageBox.Show($"The Empty File: {inputFile}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)));
                                continue;
                            }

                            var freq = inputBytes.GroupBy(b => b).ToDictionary(g => g.Key, g => g.Count());
                            var sortedSymbols = freq.OrderByDescending(kv => kv.Value).Select(kv => new SymbolFreq { Symbol = kv.Key, Frequency = kv.Value }).ToList();
                            var codeTable = new Dictionary<byte, string>();
                            BuildShannonFanoCode(sortedSymbols, codeTable, "");

                            StringBuilder bitBuilder = new StringBuilder();
                            for (int i = 0; i < inputBytes.Length; i++)
                            {
                                if (cancelRequested)
                                {
                                    shouldDeleteOutputFile = true;
                                    return;
                                }
                                pauseEvent.Wait();
                                if (cancelRequested)
                                {
                                    shouldDeleteOutputFile = true;
                                    return;
                                }
                                bitBuilder.Append(codeTable[inputBytes[i]]);
                            }

                            string bitString = bitBuilder.ToString();
                            int bitLength = bitString.Length;

                            List<byte> encodedStream = new List<byte>();
                            for (int i = 0; i < bitString.Length; i += 8)
                            {
                                if (cancelRequested)
                                {
                                    shouldDeleteOutputFile = true;
                                    return;
                                }
                                pauseEvent.Wait();
                                if (cancelRequested)
                                {
                                    shouldDeleteOutputFile = true;
                                    return;
                                }
                                string byteStr = bitString.Substring(i, Math.Min(8, bitString.Length - i)).PadRight(8, '0');
                                encodedStream.Add(Convert.ToByte(byteStr, 2));
                            }

                            string fileName = Path.GetFileName(inputFile);
                            byte[] fileNameBytes = Encoding.UTF8.GetBytes(fileName);
                            writer.Write(fileNameBytes.Length);
                            writer.Write(fileNameBytes);
                            writer.Write(originalLength);

                            writer.Write(freq.Count);
                            foreach (var kv in freq)
                            {
                                writer.Write(kv.Key);
                                byte[] codeBytes = Encoding.ASCII.GetBytes(codeTable[kv.Key]);
                                writer.Write(codeBytes.Length);
                                writer.Write(codeBytes);
                            }

                            writer.Write(bitLength);
                            writer.Write(encodedStream.ToArray());

                            fileIndex++;
                            int progressPercent = (int)(fileIndex / (double)selectedFiles.Length * 100);
                            Invoke((Action)(() => progressBarFiles.Value = progressPercent));
                        }
                    }

                    Invoke((Action)(() =>
                    {
                        progressBarFiles.Value = 100;
                        MessageBox.Show("Files compressed successfully ", "Done");

                    }));

                }
                catch (OperationCanceledException)
                {
                    Invoke((Action)(() =>
                    {
                        MessageBox.Show(" The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        progressBarFiles.Value = 0;
                    }));
                }

                catch (Exception ex)
                {
                    Invoke((Action)(() =>
                    {
                        MessageBox.Show(" Error occurred while Compressing\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        progressBarFiles.Value = 0;
                    }));
                }
                finally
                {
                    Invoke((Action)(() => {
                        if (cancelRequested)
                        {
                            if (!string.IsNullOrEmpty(currentOutputArchiveFile) && File.Exists(currentOutputArchiveFile))
                            {
                                try
                                {
                                    File.Delete(currentOutputArchiveFile);
                                }
                                catch (Exception ex)
                                {
                                    MessageBox.Show("حدث خطأ أثناء حذف الملف المؤقت:\n" + ex.Message, "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                }
                                finally
                                {
                                    currentOutputArchiveFile = null;
                                }
                            }
                            progressBarFiles.Value = 0;
                            MessageBox.Show("The operation was cancelled!", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }));
                }
                btnCancel.Enabled = false;
                btnPause.Enabled = false;
                currentOutputArchiveFile = null;
            });
        }

        private async void btnDeCompressFiles_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "Shannon-Fano Archive (*.sfamulti)|*.sfamulti",
                Title = "Choose archive to decompress"
            };
            if (ofd.ShowDialog() != DialogResult.OK) return;
            string archivePath = ofd.FileName;

            string enteredPassword = Prompt.ShowDialog("Enter Archive Password:", "Password");
            if (string.IsNullOrWhiteSpace(enteredPassword)) return;

            FolderBrowserDialog fbd = new FolderBrowserDialog
            {
                Description = "اختر مجلد حفظ الملفات المستخرجة"
            };
            if (fbd.ShowDialog() != DialogResult.OK) return;
            string outputFolder = fbd.SelectedPath;

            cancelRequested = false;
            isPaused = false;
            pauseEvent.Set();
            progressBarFiles.Value = 0;
            btnCancel.Enabled = true;
            btnPause.Enabled = true;

            await Task.Run(() =>
            {
                try
                {
                    using (BinaryReader reader = new BinaryReader(File.OpenRead(archivePath)))
                    {
                        int passwordLength = reader.ReadInt32();
                        char[] passwordChars = reader.ReadChars(passwordLength);
                        string realPassword = new string(passwordChars);

                        if (enteredPassword != realPassword)
                        {
                            Invoke((Action)(() 
                                => MessageBox.Show("Your Password Incorrect !", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)));
                            return;
                        }

                        int fileCount = reader.ReadInt32();

                        for (int i = 0; i < fileCount; i++)
                        {
                            if (cancelRequested) return;
                            pauseEvent.Wait();
                            if (cancelRequested) return;

                            int fileNameLength = reader.ReadInt32();
                            byte[] fileNameBytes = reader.ReadBytes(fileNameLength);
                            string fileName = Encoding.UTF8.GetString(fileNameBytes);

                            int originalLength = reader.ReadInt32();
                            int codeTableCount = reader.ReadInt32();
                            var codeTable = new Dictionary<byte, string>();
                            for (int j = 0; j < codeTableCount; j++)
                            {
                                byte symbol = reader.ReadByte();
                                int codeLength = reader.ReadInt32();
                                byte[] codeBytes = reader.ReadBytes(codeLength);
                                string code = Encoding.ASCII.GetString(codeBytes);
                                codeTable[symbol] = code;
                            }

                            int bitLength = reader.ReadInt32();
                            int byteLength = (bitLength + 7) / 8;
                            byte[] encodedBytes = reader.ReadBytes(byteLength);

                            var decodingTree = BuildDecodingTree(codeTable);
                            string outputFilePath = Path.Combine(outputFolder, fileName);
                            Directory.CreateDirectory(Path.GetDirectoryName(outputFilePath));
                            DecodeBitsToFile(encodedBytes, bitLength, decodingTree, outputFilePath);

                            lock (locker)
                            {
                                extractedFilesSoFar.Add(outputFilePath);
                            }
                            if (cancelRequested) return;

                            int progressPercent = (int)((i + 1) / (double)fileCount * 100);
                            Invoke((Action)(() => progressBarFiles.Value = progressPercent));
                        }
                    }

                    Invoke((Action)(() =>
                    {
                        progressBarFiles.Value = 100;
                        MessageBox.Show("All files have been decompressed", "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }));
                }
                catch (Exception ex)
                {
                    Invoke((Action)(() =>
                    {
                        MessageBox.Show("Error occurred while Decompressing :\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        progressBarFiles.Value = 0;
                    }));
                }
                finally
                {
                    Invoke((Action)(() => {
                        btnCancel.Enabled = false;
                        btnPause.Enabled = false;
                        if (cancelRequested)
                        {
                            progressBarFiles.Value = 0;
                            MessageBox.Show("The operation was cancelled!", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }));
                }
            });
        }

        private async void btnExtractSingleFile_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "Shannon-Fano Archive (*.sfamulti)|*.sfamulti",
                Title = "Select the compressed archive "
            };

            if (ofd.ShowDialog() != DialogResult.OK) return;
            string archivePath = ofd.FileName;

            string enteredPassword = Prompt.ShowDialog("Enter Archive Password:", "Password");
            if (string.IsNullOrWhiteSpace(enteredPassword)) return;

            List<string> filesInArchive = GetFileNamesFromArchive(archivePath, out string storedPassword);
            if (filesInArchive.Count == 0)
            {
                MessageBox.Show("The archive is empty or invalid !", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (enteredPassword != storedPassword)
            {
                MessageBox.Show("Your Password Incorrect !", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var selectionForm = new Form6(filesInArchive,this);
            if (selectionForm.ShowDialog() != DialogResult.OK) return;

            string fileNameToExtract = selectionForm.SelectedFileName;
            if (string.IsNullOrEmpty(fileNameToExtract))
            {
                MessageBox.Show("No file was selected !", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            FolderBrowserDialog fbd = new FolderBrowserDialog
            {
                Description = "Select the folder to save the extracted file"
            };
            if (fbd.ShowDialog() != DialogResult.OK) return;

            string outputFolder = fbd.SelectedPath;
            cancelRequested = false;
            progressBarFiles.Value = 0;
            btnCancel.Enabled = true;

            await Task.Run(() =>
            {
                try
                {
                    ExtractSingleFile(archivePath, fileNameToExtract, outputFolder);

                    Invoke((Action)(() =>
                    {
                        if (cancelRequested)
                        {
                            progressBarFiles.Value = 0;
                            MessageBox.Show("The operation was cancelled!", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                        else
                        {
                            progressBarFiles.Value = 100;
                            MessageBox.Show($"File extracted :\n{Path.Combine(outputFolder, fileNameToExtract)}", "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }));
                    
                }
                catch (Exception ex)
                {
                    Invoke((Action)(() =>
                    {
                        MessageBox.Show($"Error occurred while extracting the file !\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }));
                }
                finally
                {
                    Invoke((Action)(() => {
                        btnCancel.Enabled = false;
                    }));
                }
            });
        }


        private List<string> GetFileNamesFromArchive(string archivePath, out string password)
        {
            List<string> fileNames = new List<string>();
            password = null;

            using (BinaryReader reader = new BinaryReader(File.OpenRead(archivePath)))
            {
                int passwordLength = reader.ReadInt32();
                password = Encoding.UTF8.GetString(reader.ReadBytes(passwordLength));

                int fileCount = reader.ReadInt32();

                for (int i = 0; i < fileCount; i++)
                {
                    int nameLength = reader.ReadInt32();
                    string name = Encoding.UTF8.GetString(reader.ReadBytes(nameLength));
                    fileNames.Add(name);

                    reader.ReadInt32(); // originalLength
                    int freqCount = reader.ReadInt32();
                    for (int j = 0; j < freqCount; j++)
                    {
                        reader.ReadByte(); // symbol
                        int codeLen = reader.ReadInt32();
                        reader.ReadBytes(codeLen); // skip code bytes
                    }
                    int bitLength = reader.ReadInt32();
                    int byteLength = (bitLength + 7) / 8;
                    reader.ReadBytes(byteLength);
                }
            }
            return fileNames;
        }

        private void ExtractSingleFile(string archivePath, string fileNameToExtract, string outputFolder)
        {
            using (BinaryReader reader = new BinaryReader(File.OpenRead(archivePath)))
            {
                int passwordLength = reader.ReadInt32();
                reader.ReadBytes(passwordLength); // skip password

                int fileCount = reader.ReadInt32();

                for (int i = 0; i < fileCount; i++)
                {
                    int nameLength = reader.ReadInt32();
                    string fileName = Encoding.UTF8.GetString(reader.ReadBytes(nameLength));

                    int originalLength = reader.ReadInt32();
                    int codeTableCount = reader.ReadInt32();

                    var codeTable = new Dictionary<byte, string>();
                    for (int j = 0; j < codeTableCount; j++)
                    {
                        byte symbol = reader.ReadByte();
                        int codeLength = reader.ReadInt32();
                        byte[] codeBytes = reader.ReadBytes(codeLength);
                        string code = Encoding.ASCII.GetString(codeBytes);
                        codeTable[symbol] = code;
                    }

                    int bitLength = reader.ReadInt32();
                    int byteLength = (bitLength + 7) / 8;
                    byte[] encodedBytes = reader.ReadBytes(byteLength);

                    if (fileName == fileNameToExtract)
                    {
                        string outputPath = Path.Combine(outputFolder, fileName);
                        Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
                        extractedFilesSoFar.Add(outputPath);
                        var decodingTree = BuildDecodingTree(codeTable);
                        DecodeBitsToFile(encodedBytes, bitLength, decodingTree, outputPath);
                        return;
                    }
                }

                throw new FileNotFoundException("the file is not found in this archive  !");
            }
        }
        private void btnCancel_Click(object sender, EventArgs e)
        {
            cancelRequested = true;
            pauseEvent.Set();
            btnCancel.Enabled = false;
            progressBarFiles.Value = 0;
            // 🗑 حذف الأرشيف المؤقت إن وُجد
            if (!string.IsNullOrEmpty(currentOutputArchiveFile) && File.Exists(currentOutputArchiveFile))
            {
                try { File.Delete(currentOutputArchiveFile); } catch { }
                currentOutputArchiveFile = null;
            }

            // 🗑 حذف الملفات المفكوكة إن وُجدت
            lock (locker)
            {
                foreach (var file in extractedFilesSoFar)
                {
                    try { if (File.Exists(file)) File.Delete(file); } catch { }
                }
                extractedFilesSoFar.Clear();
            }
        }

        private void btnPause_Click(object sender, EventArgs e)
        {
            if (isPaused)
            {
                pauseEvent.Set();
                btnPause.Text = "Pause";
                isPaused = false;
            }
            else
            {
                pauseEvent.Reset();
                btnPause.Text = "Resume";
                isPaused = true;
            }
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            // طلب إلغاء أي عملية جارية
            cancelRequested = true;

            // التأكد من عدم تعليق الخيط في حالة كان متوقف
            pauseEvent.Set();

            // تعطيل الأزرار لمنع أي عمليات أخرى
            btnCancel.Enabled = false;
            btnPause.Enabled = false;

            // إعادة تعيين شريط التقدم
            progressBarFiles.Value = 0;

            // إغلاق النموذج الحالي وفتح النموذج السابق
            this.Close();
            Form7 f2 = new Form7();
            f2.Show();
        }

        private void Form9_Load(object sender, EventArgs e)
        {

        }
    }
}
