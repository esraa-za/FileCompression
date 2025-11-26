using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FilesCompressionProject
{
    public partial class Form10 : Form
    {
        private string currentOutputArchiveFile = null;
        private List<string> extractedFilesSoFar = new List<string>();

        private readonly object locker = new object();

        private volatile bool cancelRequested = false;
        bool cancelMessageShown = false;

        private bool isPaused = false;

        CancellationTokenSource cts;
        private ManualResetEventSlim pauseEvent;
        public Form10()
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

        private List<string> GetFileNamesFromArchive(string archivePath)
        {
            List<string> fileNames = new List<string>();

            using (FileStream fs = new FileStream(archivePath, FileMode.Open))
            {
                byte[] salt = new byte[16];
                fs.Read(salt, 0, salt.Length);

                string password = Prompt.ShowDialog("Enter Your Password :", "Password");
                if (string.IsNullOrWhiteSpace(password))
                    throw new Exception("Please Enter Your Password !");

                using (Aes aes = CreateAes(password, salt))
                using (CryptoStream cryptoStream = new CryptoStream(fs, aes.CreateDecryptor(), CryptoStreamMode.Read))
                using (BinaryReader reader = new BinaryReader(cryptoStream))
                {
                    int folderNameLength = reader.ReadInt32();
                    reader.ReadChars(folderNameLength); // تجاهل اسم المجلد

                    int fileCount = reader.ReadInt32();

                    for (int i = 0; i < fileCount; i++)
                    {
                        int fileNameLength = reader.ReadInt32();
                        string fileName = new string(reader.ReadChars(fileNameLength));
                        fileNames.Add(fileName);

                        int originalLength = reader.ReadInt32();
                        int codeTableCount = reader.ReadInt32();

                        for (int j = 0; j < codeTableCount; j++)
                        {
                            reader.ReadByte(); // symbol
                            int codeLen = reader.ReadInt32();
                            reader.ReadChars(codeLen); // code
                        }

                        int bitLength = reader.ReadInt32();
                        int byteLength = (bitLength + 7) / 8;
                        reader.ReadBytes(byteLength); // skip encoded bytes
                    }
                }
            }

            return fileNames;
        }
        private void ExtractSingleFile(string archivePath, string targetFileName, string outputFolder, string password)
        {
            using (FileStream fs = new FileStream(archivePath, FileMode.Open))
            {
                byte[] salt = new byte[16];
                fs.Read(salt, 0, salt.Length);

                using (Aes aes = CreateAes(password, salt))
                using (CryptoStream cryptoStream = new CryptoStream(fs, aes.CreateDecryptor(), CryptoStreamMode.Read))
                {
                    var memoryStream = new MemoryStream();
                    cryptoStream.CopyTo(memoryStream);  // فك تشفير كامل إلى الذاكرة
                    cryptoStream.Close(); // أغلق stream التشفير لتجنّب أخطاء البادينغ
                    memoryStream.Position = 0;

                    using (BinaryReader reader = new BinaryReader(memoryStream))
                    {
                        int folderNameLength = reader.ReadInt32();
                        string baseFolderName = new string(reader.ReadChars(folderNameLength));

                        int fileCount = reader.ReadInt32();

                        for (int i = 0; i < fileCount; i++)
                        {
                            int fileNameLength = reader.ReadInt32();
                            string fileName = new string(reader.ReadChars(fileNameLength));

                            int originalLength = reader.ReadInt32();
                            int codeTableCount = reader.ReadInt32();

                            var codeTable = new Dictionary<byte, string>();
                            for (int j = 0; j < codeTableCount; j++)
                            {
                                if (cancelRequested)
                                {
                                    if (!cancelMessageShown)
                                    {
                                        cancelMessageShown = true;
                                        Invoke((Action)(() => MessageBox.Show("The operation was canceled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning)));
                                    }
                                    return;
                                }
                                byte symbol = reader.ReadByte();
                                int codeLength = reader.ReadInt32();
                                string code = new string(reader.ReadChars(codeLength));
                                codeTable[symbol] = code;
                            }

                            int bitLength = reader.ReadInt32();
                            int byteLength = (bitLength + 7) / 8;
                            byte[] encodedBytes = reader.ReadBytes(byteLength);

                            if (fileName == targetFileName)
                            {
                                var decodingTree = BuildDecodingTree(codeTable);
                                var decoded = DecodeBits(encodedBytes, bitLength, decodingTree).ToArray();

                                string outputPath = Path.Combine(outputFolder, fileName);
                                Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
                                File.WriteAllBytes(outputPath, decoded);
                                return; // 🟢 نخرج فورًا من الدالة بدون استكمال القراءة
                            }
                        }

                        throw new FileNotFoundException("the file is not found in this archive  !");
                    }
                }
            }
        }
        List<byte> DecodeBits(byte[] encodedBytes, int bitLength, ShannonFanoNode root)
        {
            List<byte> decodedBytes = new List<byte>();
            ShannonFanoNode current = root;
            int totalBitsProcessed = 0;

            foreach (byte b in encodedBytes)
            {
                for (int bitIndex = 7; bitIndex >= 0; bitIndex--)
                {

                    if (cancelRequested)
                    {
                        Invoke((Action)(() =>
                        {
                            if (!cancelMessageShown)
                            {
                                cancelMessageShown = true;
                                Invoke((Action)(() => MessageBox.Show("The operation was canceled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning)));
                            }
                            progressBarFolder.Value = 0;
                        }));
                        break;
                    }
                    if (totalBitsProcessed == bitLength)
                        break;

                    bool bit = ((b >> bitIndex) & 1) == 1;
                    current = bit ? current.Right : current.Left;

                    if (current.Symbol.HasValue)
                    {
                        decodedBytes.Add(current.Symbol.Value);
                        current = root;
                    }

                    totalBitsProcessed++;
                }
            }
            return decodedBytes;
        }

        private async void btnExtractSingleFile_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "Shannon-Fano Archive (*.sfa)|*.sfa",
                Title = "Select the archive "
            };

            if (ofd.ShowDialog() != DialogResult.OK) return;

            string archivePath = ofd.FileName;

            // استخرج قائمة الملفات داخل الأرشيف
            List<string> filesInArchive;
            try
            {
                filesInArchive = GetFileNamesFromArchive(archivePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(" Failed in reading archive :\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;  
            }

            if (filesInArchive.Count == 0)
            {
                MessageBox.Show("The archive is empty or invalid !", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // اختيار الملف
            var selectionForm = new Form6(filesInArchive,this); // نفس النافذة المستخدمة في Huffman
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

            string password = Prompt.ShowDialog("Enter Your Password :", "Password");
            if (string.IsNullOrWhiteSpace(password)) return;

            cancelRequested = false;
            progressBarFolder.Value = 0;
            btnCancel.Enabled = true;
            cancelMessageShown = false;

            await Task.Run(() =>
            {
                try
                {
                    ExtractSingleFile(archivePath, fileNameToExtract, outputFolder, password);

                    Invoke((Action)(() =>
                    {
                        if (cancelRequested)
                        {
                            if (!cancelMessageShown)
                            {
                                cancelMessageShown = true;
                                Invoke((Action)(() => MessageBox.Show("The operation was cancel !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning)));
                            }
                        }
                        else
                        {
                            progressBarFolder.Value = 100;
                            MessageBox.Show($"File extracted :\n{Path.Combine(outputFolder, fileNameToExtract)}", "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }));

                  
                }
                catch (CryptographicException)
                {
                    Invoke((Action)(() =>
                        MessageBox.Show("Your Password Incorrect !", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)));
                }
                catch (Exception ex)
                {
                    Invoke(new Action(() =>
                    {
                        MessageBox.Show("Error occurred while extracting the file !\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }));
                }
                finally
                {
                    Invoke((Action)(() => btnCancel.Enabled = false));
                }
            });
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
            progressBarFolder.Value = 0;

            // إغلاق النموذج الحالي وفتح النموذج السابق
            this.Close();
            Form7 f2 = new Form7();
            f2.Show();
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

        private void btnCancel_Click(object sender, EventArgs e)
        {
            cancelRequested = true;
            pauseEvent.Set();
            btnCancel.Enabled = false;
            progressBarFolder.Value = 0;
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

        private async void btnDeCompressFolder_Click(object sender, EventArgs e)
        {
            string baseFolderName = null;

            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "Shannon-Fano Archive (*.sfa)|*.sfa",
                Title = "Select the archive to decompress"
            };
            if (ofd.ShowDialog() != DialogResult.OK) return;
            string archivePath = ofd.FileName;

            FolderBrowserDialog fbd = new FolderBrowserDialog { Description = "Select the folder to save the extracted file" };
            if (fbd.ShowDialog() != DialogResult.OK) return;
            string outputFolder = fbd.SelectedPath;
            string folderPath = fbd.SelectedPath;

            string password = Prompt.ShowDialog("Enter your Password :", "Password");
            if (string.IsNullOrWhiteSpace(password)) return;

            cancelRequested = false;
            pauseEvent.Set();
            progressBarFolder.Value = 0;
            btnCancel.Enabled = true;
            btnPause.Enabled = true;
            btnPause.Text = "Pause";
            isPaused = false;

            await Task.Run(() =>
            {
                var filesToCompress = GetAllFilesWithRelativePaths(folderPath);
                try
                {
                    using (FileStream fs = new FileStream(archivePath, FileMode.Open))
                    {
                        byte[] salt = new byte[16];
                        fs.Read(salt, 0, salt.Length);

                        using (Aes aes = CreateAes(password, salt))
                        using (CryptoStream cryptoStream = new CryptoStream(fs, aes.CreateDecryptor(), CryptoStreamMode.Read))
                        using (BinaryReader reader = new BinaryReader(cryptoStream))
                        {
                            int folderNameLength = reader.ReadInt32();
                            baseFolderName = new string(reader.ReadChars(folderNameLength));
                            int fileCount = reader.ReadInt32();
                            int totalFiles = filesToCompress.Count;
                            int processedFiles = 0;
                            for (int i = 0; i < fileCount; i++)
                            {
                                if (cancelRequested) return;
                                pauseEvent.Wait();
                                if (cancelRequested) return;

                                int fileNameLength = reader.ReadInt32();
                                if (fileNameLength < 0 || fileNameLength > 1000)
                                    throw new InvalidDataException("اسم الملف غير صالح أو تالف");

                                string fileName = new string(reader.ReadChars(fileNameLength));

                                int originalLength = reader.ReadInt32();
                                int codeTableCount = reader.ReadInt32();

                                var codeTable = new Dictionary<byte, string>();
                                for (int j = 0; j < codeTableCount; j++)
                                {
                                    if (cancelRequested) return;
                                    pauseEvent.Wait();
                                    if (cancelRequested) return;

                                    byte symbol = reader.ReadByte();
                                    int codeLength = reader.ReadInt32();
                                    string code = new string(reader.ReadChars(codeLength));
                                    codeTable[symbol] = code;
                                }

                                int bitLength = reader.ReadInt32();
                                int byteLength = (bitLength + 7) / 8;

                                if (byteLength > 1024 * 1024 * 500)
                                    throw new InvalidDataException("حجم الملف المشفر غير منطقي أو تالف");

                                byte[] encodedBytes = reader.ReadBytes(byteLength);
                                if (encodedBytes.Length != byteLength)
                                    throw new EndOfStreamException("لم يتم قراءة البيانات المشفرة بالكامل");

                                var decodingTree = BuildDecodingTree(codeTable);

                                string outputFilePath = Path.Combine(outputFolder, baseFolderName, fileName);
                                Directory.CreateDirectory(Path.GetDirectoryName(outputFilePath));

                                lock (locker)
                                {
                                    extractedFilesSoFar.Add(outputFilePath);
                                }

                                DecodeBitsToFile(encodedBytes, bitLength, decodingTree, outputFilePath);
                                processedFiles++;

                                if (cancelRequested) return;

                                int progressPercent = (int)((processedFiles / (double)totalFiles) * 100);
                                if (progressPercent > 100) progressPercent = 100;
                                if (progressPercent < 0) progressPercent = 0;

                                Invoke((Action)(() =>
                                {
                                    progressBarFolder.Value = progressPercent;
                                }));
                            }
                        }
                    }
                    Invoke(new Action(() =>
                    {
                        progressBarFolder.Value = 100;
                        MessageBox.Show("تم فك ضغط المجلد بنجاح", "تم", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }));
                }
                catch (OperationCanceledException)
                {
                    Invoke((Action)(() =>
                    {
                        progressBarFolder.Value = 0;
                        MessageBox.Show("تم إلغاء عملية فك الضغط", "تم الإلغاء", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }));
                }
                catch (CryptographicException)
                {
                    Invoke(new Action(() =>
                        MessageBox.Show("كلمة السر خاطئة!", "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error)));
                }
                catch (Exception ex)
                {
                    Invoke(new Action(() =>
                        MessageBox.Show("حدث خطأ أثناء فك الضغط:\n" + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error)));
                }
                finally
                {
                    Invoke(new Action(() =>
                    {
                        btnCancel.Enabled = false;
                        btnPause.Enabled = false;
                        if (cancelRequested)
                        {
                            string extractedRootFolder = Path.Combine(outputFolder, baseFolderName);
                            if (Directory.Exists(extractedRootFolder) && !Directory.EnumerateFileSystemEntries(extractedRootFolder).Any())
                            {
                                try { Directory.Delete(extractedRootFolder); } catch { }
                            }
                            progressBarFolder.Value = 0;
                            MessageBox.Show("تم إلغاء عملية فك الضغط", "تم الإلغاء", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }));
                }
            });
        }
        private List<(string relativePath, string fullPath)> GetAllFilesWithRelativePaths(string baseFolder)
        {
            var allFiles = new List<(string, string)>();
            foreach (var file in Directory.GetFiles(baseFolder, "*", SearchOption.AllDirectories))
            {
                if (cancelRequested)
                {
                    Invoke((Action)(() =>
                    {
                        MessageBox.Show(".تم إلغاء العملية", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                        progressBarFolder.Value = 0;
                    }));
                    break;
                }
                string relativePath = GetRelativePath(baseFolder, file)
                                          .Replace('/', Path.DirectorySeparatorChar);
                allFiles.Add((relativePath, file));
            }
            return allFiles;
        }
        public static string GetRelativePath(string relativeTo, string path)
        {
            Uri pathUri = new Uri(path);
            // تأكد أن relativeTo ينتهي بـ '\'
            if (!relativeTo.EndsWith(Path.DirectorySeparatorChar.ToString()))
                relativeTo += Path.DirectorySeparatorChar;
            Uri folderUri = new Uri(relativeTo);
            return Uri.UnescapeDataString(folderUri.MakeRelativeUri(pathUri).ToString().Replace('/', Path.DirectorySeparatorChar));
        }
        class CompressedFile
        {
            public int OriginalLength; // طول البيانات الأصلية
            public Dictionary<byte, string> CodeTable; // جدول التشفير (رمز ⇐ كود ثنائي)
            public byte[] EncodedStream; // البيانات المضغوطة
            public int BitLength; // عدد البتات الفعلي قبل التكميل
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
                if (cancelRequested)
                {
                    Invoke((Action)(() =>
                    {
                        MessageBox.Show(".تم إلغاء العملية", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                        progressBarFolder.Value = 0;
                    }));
                    return;
                }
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
        private async void btnCompressFolder_Click(object sender, EventArgs e)
        {
            bool shouldDeleteOutputFile = false;

            FolderBrowserDialog fbd = new FolderBrowserDialog { Description = "اختر المجلد لضغطه" };
            if (fbd.ShowDialog() != DialogResult.OK) return;

            string folderPath = fbd.SelectedPath;
            SaveFileDialog sfd = new SaveFileDialog { Filter = "Shannon-Fano Archive|*.sfa", FileName = "archive.sfa" };
            if (sfd.ShowDialog() != DialogResult.OK) return;

            string password = Prompt.ShowDialog("أدخل كلمة المرور", "Password");
            if (string.IsNullOrWhiteSpace(password)) return;

            cancelRequested = false;
            pauseEvent.Set();
            progressBarFolder.Value = 0;
            btnCancel.Enabled = true;
            btnPause.Enabled = true;
            btnPause.Text = "Pause";
            isPaused = false;

            var filesToCompress = GetAllFilesWithRelativePaths(folderPath);
            var compressedFiles = new Dictionary<string, CompressedFile>();
            long totalBytes = filesToCompress.Sum(f => new FileInfo(f.fullPath).Length);
            long processedBytes = 0;

            await Task.Run(() =>
            {
                try
                {
                    foreach (var (relativePath, fullPath) in filesToCompress)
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

                        byte[] inputBytes = File.ReadAllBytes(fullPath);
                        var freq = inputBytes.GroupBy(b => b)
                                             .ToDictionary(g => g.Key, g => g.Count());

                        var sortedSymbols = freq.OrderByDescending(kv => kv.Value)
                                                .Select(kv => new SymbolFreq { Symbol = kv.Key, Frequency = kv.Value })
                                                .ToList();

                        var codeTable = new Dictionary<byte, string>();
                        BuildShannonFanoCode(sortedSymbols, codeTable, "");

                        List<byte> encodedStream = new List<byte>();
                        int bitCount = 0;
                        byte currentByte = 0;

                        foreach (byte b in inputBytes)
                        {
                            string code = codeTable[b];
                            foreach (char c in code)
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

                                currentByte <<= 1;
                                if (c == '1') currentByte |= 1;
                                bitCount++;

                                if (bitCount == 8)
                                {
                                    encodedStream.Add(currentByte);
                                    bitCount = 0;
                                    currentByte = 0;
                                }
                            }
                        }
                        if (bitCount > 0)
                        {
                            currentByte <<= (8 - bitCount);
                            encodedStream.Add(currentByte);
                        }

                        compressedFiles[relativePath] = new CompressedFile
                        {
                            OriginalLength = inputBytes.Length,
                            CodeTable = codeTable,
                            EncodedStream = encodedStream.ToArray(),
                            BitLength = inputBytes.Sum(b => codeTable[b].Length)
                        };
                        processedBytes += inputBytes.Length;
                        int progressPercent = (int)((processedBytes / (double)totalBytes) * 100);
                        Invoke((Action)(() => progressBarFolder.Value = Math.Min(100, progressPercent)));
                    }

                    byte[] salt = new byte[16];
                    using (var rng = RandomNumberGenerator.Create())
                        rng.GetBytes(salt);

                    using (FileStream fs = new FileStream(sfd.FileName, FileMode.Create))
                    {
                        fs.Write(salt, 0, salt.Length);

                        using (Aes aes = CreateAes(password, salt))
                        using (CryptoStream cryptoStream = new CryptoStream(fs, aes.CreateEncryptor(), CryptoStreamMode.Write))
                        using (BinaryWriter writer = new BinaryWriter(cryptoStream))
                        {
                            string folderName = Path.GetFileName(folderPath.TrimEnd(Path.DirectorySeparatorChar));
                            writer.Write(folderName.Length);
                            writer.Write(folderName.ToCharArray());
                            writer.Write(compressedFiles.Count);
                            int totalFiles = filesToCompress.Count;
                            int processedFiles = 0;

                            foreach (var kv in compressedFiles)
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


                                writer.Write(kv.Key.Length);
                                writer.Write(kv.Key.ToCharArray());
                                writer.Write(kv.Value.OriginalLength);
                                writer.Write(kv.Value.CodeTable.Count);
                                foreach (var code in kv.Value.CodeTable)
                                {
                                    if (cancelRequested)
                                    {
                                        Invoke((Action)(() =>
                                        {
                                            MessageBox.Show(".تم إلغاء العملية", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                            progressBarFolder.Value = 0;
                                        }));
                                        return;
                                    }
                                    pauseEvent.Wait();


                                    writer.Write(code.Key);
                                    writer.Write(code.Value.Length);
                                    writer.Write(code.Value.ToCharArray());
                                }
                                processedFiles++;
                                int progressPercent = (int)((processedFiles / (double)totalFiles) * 100);
                                if (progressPercent > 100) progressPercent = 100;
                                if (progressPercent < 0) progressPercent = 0;

                                Invoke((Action)(() =>
                                {
                                    progressBarFolder.Value = progressPercent;
                                }));
                                writer.Write(kv.Value.BitLength);
                                writer.Write(kv.Value.EncodedStream);
                            }
                        }
                    }
                    Invoke((Action)(() =>
                    {
                        progressBarFolder.Value = 100;
                        MessageBox.Show("تم ضغط المجلد بنجاح", "تم", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }));
                }
                catch (Exception ex)
                {
                    Invoke((Action)(() => MessageBox.Show("حدث خطأ أثناء الضغط:\n" + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error)));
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
                                    MessageBox.Show("حدث خطأ أثناء حذف الملف المؤقت:\n" + ex.Message, "تحذير", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                }
                                finally
                                {
                                    currentOutputArchiveFile = null;
                                }
                            }
                            progressBarFolder.Value = 0;
                            MessageBox.Show("تم إلغاء عملية الضغط", "تم الإلغاء", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }));
                }
                Invoke((Action)(() =>
                {
                    btnCancel.Enabled = false;
                    btnPause.Enabled = false;
                    currentOutputArchiveFile = null;
                }));
            });
        }
        class ShannonFanoNode
        {
            public byte? Symbol; // null إذا ليست ورقة
            public ShannonFanoNode Left;
            public ShannonFanoNode Right;
        }
        void DecodeBitsToFile(byte[] encodedBytes, int bitLength, ShannonFanoNode root, string outputPath)
        {
            FileStream fs = null;
            try
            {
                fs = new FileStream(outputPath, FileMode.Create);
                ShannonFanoNode current = root;
                int totalBitsProcessed = 0;

                foreach (byte b in encodedBytes)
                {
                    for (int bitIndex = 7; bitIndex >= 0; bitIndex--)
                    {
                        if (cancelRequested)
                            throw new OperationCanceledException("تم إلغاء عملية فك الضغط");

                        if (totalBitsProcessed == bitLength)
                            return;

                        bool bit = ((b >> bitIndex) & 1) == 1;
                        current = bit ? current.Right : current.Left;

                        if (current.Symbol.HasValue)
                        {
                            fs.WriteByte(current.Symbol.Value);
                            current = root;
                        }

                        totalBitsProcessed++;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                fs?.Close();
                if (File.Exists(outputPath))
                {
                    try { File.Delete(outputPath); } catch { }
                }
                throw;
            }
            finally
            {
                fs?.Close();
            }
        }
        ShannonFanoNode BuildDecodingTree(Dictionary<byte, string> codeTable)
        {
            ShannonFanoNode root = new ShannonFanoNode();
            foreach (var kvp in codeTable)
            {
                if (cancelRequested)
                {
                    Invoke((Action)(() =>
                    {
                        MessageBox.Show(".تم إلغاء العملية", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        progressBarFolder.Value = 0;
                    }));
                    break;
                }
                byte symbol = kvp.Key;
                string code = kvp.Value;
                ShannonFanoNode current = root;
                foreach (char bit in code)
                {
                    if (bit == '0')
                    {
                        if (current.Left == null)
                            current.Left = new ShannonFanoNode();
                        current = current.Left;
                    }
                    else // bit == '1'
                    {
                        if (current.Right == null)
                            current.Right = new ShannonFanoNode();
                        current = current.Right;
                    }
                }
                current.Symbol = symbol;
            }
            return root;
        }
        private static Aes CreateAes(string password, byte[] salt)
        {
            var keyGen = new Rfc2898DeriveBytes(password, salt, 100_000); // تقوية المفتاح
            Aes aes = Aes.Create();
            aes.Key = keyGen.GetBytes(32); // 256-bit key
            aes.IV = keyGen.GetBytes(16);  // 128-bit IV
            return aes;
        }

        private void Form10_Load(object sender, EventArgs e)
        {

        }
    }
}
