using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace FilesCompressionProject
{
    public partial class Form5 : Form
    {
        private readonly object locker = new object();
        private volatile bool cancelRequested = false;

        private bool isPaused = false;

        private ManualResetEventSlim pauseEvent;

        public Form5()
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


        class CompressedFile
        {
            public int OriginalLength;
            public Dictionary<byte, int> FrequencyTable;
            public byte[] EncodedStream;
            public int BitLength;
        }


        public class Node : IComparable<Node>
        {
            public byte Symbol;
            public int Freq;
            public Node Left, Right;

            public bool IsLeaf => Left == null && Right == null;
            public int CompareTo(Node other)
            {
                return this.Freq.CompareTo(other.Freq);
            }
        }

        // تعريف عقدة هوفمان
        public class HuffmanNode
        {
            public byte? Symbol;
            public HuffmanNode Left, Right;

            public HuffmanNode() { }
            public HuffmanNode(byte symbol)
            {
                Symbol = symbol;
            }
        }


        private void UpdateProgress(int value)
        {
            Invoke((Action)(() =>
            {
                if (value >= progressBarFiles.Minimum && value <= progressBarFiles.Maximum)
                    progressBarFiles.Value = value;
            }));
        }


        private void GenerateCodeMap(Node node, string code, Dictionary<byte, string> map)
        {
            if (node == null) return;
            if (node.Left == null && node.Right == null)
                map[node.Symbol] = code;
            else
            {
                GenerateCodeMap(node.Left, code + "0", map);
                GenerateCodeMap(node.Right, code + "1", map);
            }
        }

        private static Aes CreateAes(string password, byte[] salt)
        {
            var keyGen = new Rfc2898DeriveBytes(password, salt, 10000);
            Aes aes = Aes.Create();
            aes.Key = keyGen.GetBytes(32); // AES-256
            aes.IV = keyGen.GetBytes(16);  // AES IV
            aes.Padding = PaddingMode.PKCS7;
            return aes;
        }

        private static byte[] GenerateRandomBytes(int length)
        {
            byte[] bytes = new byte[length];
            using (var rng = new RNGCryptoServiceProvider())
                rng.GetBytes(bytes);
            return bytes;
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
            Form2 f2 = new Form2();
            f2.Show();
        }

        private void Form5_Load(object sender, EventArgs e)
        {

        }

        private List<string> GetAllFilesRecursively(string folderPath)
        {
            List<string> allFiles = new List<string>();
            foreach (string file in Directory.GetFiles(folderPath))
                allFiles.Add(file);

            foreach (string dir in Directory.GetDirectories(folderPath))
                allFiles.AddRange(GetAllFilesRecursively(dir));

            return allFiles;
        }

        void BuildTable(Node node, string path, Dictionary<byte, string> table)
        {
            if (node.Left == null && node.Right == null)
            {
                table[node.Symbol] = path;
                return;
            }
            BuildTable(node.Left, path + "0", table);
            BuildTable(node.Right, path + "1", table);
        }

        public static string GetRelativePath(string basePath, string fullPath)
        {
            Uri baseUri = new Uri(AppendDirectorySeparatorChar(basePath));
            Uri fullUri = new Uri(fullPath);
            Uri relativeUri = baseUri.MakeRelativeUri(fullUri);
            return Uri.UnescapeDataString(relativeUri.ToString().Replace('/', Path.DirectorySeparatorChar));
        }

        private static string AppendDirectorySeparatorChar(string path)
        {

            if (!path.EndsWith(Path.DirectorySeparatorChar.ToString()))
                return path + Path.DirectorySeparatorChar;
            return path;
        }

        CancellationTokenSource cts;
        private async void btnCompressFolder_Click(object sender, EventArgs e)
        {
            cts = new CancellationTokenSource();
            CancellationToken token = cts.Token;

            cancelRequested = false;
            pauseEvent.Set(); // تأكد من أن العملية غير متوقفة
            progressBarFiles.Value = 0;

            FolderBrowserDialog fbd = new FolderBrowserDialog { Description = "Choose Folder To Compress .." };
            if (fbd.ShowDialog() != DialogResult.OK) return;

            string folderPath = fbd.SelectedPath;
            SaveFileDialog sfd = new SaveFileDialog { Filter = "Huffman Archive|*.huffs", FileName = "archive.huffs" };
            if (sfd.ShowDialog() != DialogResult.OK) return;

            string outputPath = sfd.FileName;

            string password = Prompt.ShowDialog("Enter your Password :", "Password");
            if (string.IsNullOrWhiteSpace(password)) return;

            btnPause.Enabled = true;
            btnCancel.Enabled = true;

            List<string> filesToCompress = GetAllFilesRecursively(folderPath);
            Dictionary<string, CompressedFile> compressedResults = new Dictionary<string, CompressedFile>();

            await Task.Run(() =>
            {
                try
                {
                    Parallel.ForEach(filesToCompress, new ParallelOptions { CancellationToken = token }, (filePath, state, index) =>
                    {
                        if (token.IsCancellationRequested || cancelRequested)
                        {
                            state.Stop();
                            return;
                        }
                        pauseEvent.Wait();


                        byte[] data = File.ReadAllBytes(filePath);
                        Dictionary<byte, int> freq = data.GroupBy(b => b).ToDictionary(g => g.Key, g => g.Count());

                        List<Node> nodes = freq.Select(kv => new Node { Symbol = kv.Key, Freq = kv.Value }).ToList();

                        while (nodes.Count > 1)
                        {
                            pauseEvent.Wait();

                            if (cancelRequested || token.IsCancellationRequested)
                            {
                                state.Stop();
                                return;
                            }

                            nodes.Sort();
                            Node parent = new Node { Left = nodes[0], Right = nodes[1], Freq = nodes[0].Freq + nodes[1].Freq };
                            nodes.RemoveRange(0, 2);
                            nodes.Add(parent);
                        }

                        Node root = nodes[0];
                        Dictionary<byte, string> table = new Dictionary<byte, string>();
                        BuildTable(root, "", table);

                        using (MemoryStream bitStream = new MemoryStream())
                        {
                            int bitLength = 0;
                            byte currentByte = 0;
                            int bitPos = 0;

                            foreach (byte b in data)
                            {
                                pauseEvent.Wait();
                                if (cancelRequested || token.IsCancellationRequested)
                                {
                                    state.Stop();
                                    return;
                                }

                                string code = table[b];
                                foreach (char bit in code)
                                {
                                    if (bit == '1')
                                        currentByte |= (byte)(1 << (7 - bitPos));

                                    bitPos++;
                                    bitLength++;

                                    if (bitPos == 8)
                                    {
                                        bitStream.WriteByte(currentByte);
                                        currentByte = 0;
                                        bitPos = 0;
                                    }
                                }
                            }

                            if (bitPos > 0)
                                bitStream.WriteByte(currentByte);

                            string relativePath = GetRelativePath(folderPath, filePath);

                            lock (locker)
                            {
                                compressedResults[relativePath] = new CompressedFile
                                {
                                    OriginalLength = data.Length,
                                    FrequencyTable = freq,
                                    EncodedStream = bitStream.ToArray(),
                                    BitLength = bitLength
                                };
                            }

                            Invoke((Action)(() =>
                                UpdateProgress((int)(((index + 1) / (double)filesToCompress.Count) * 100))));
                        }
                    });

                    if (cancelRequested || token.IsCancellationRequested)
                    {
                        Invoke((Action)(() =>
                        {
                            progressBarFiles.Value = 0;
                            btnCancel.Enabled = false;
                            MessageBox.Show("The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }));
                        return;
                    }

                    using (FileStream fs = File.Create(outputPath))
                    {
                        byte[] salt = GenerateRandomBytes(16);
                        var aes = CreateAes(password, salt);
                        byte[] header = Encoding.UTF8.GetBytes("HUFFENC");
                        fs.Write(header, 0, header.Length);
                        fs.Write(salt, 0, salt.Length);

                        using (CryptoStream cs = new CryptoStream(fs, aes.CreateEncryptor(), CryptoStreamMode.Write))
                        using (BinaryWriter bw = new BinaryWriter(cs))
                        {
                            bw.Write(compressedResults.Count);

                            foreach (var kv in compressedResults)
                            {
                                string relativePath = kv.Key;
                                CompressedFile cf = kv.Value;

                                byte[] pathBytes = Encoding.UTF8.GetBytes(relativePath);
                                bw.Write(pathBytes.Length);
                                bw.Write(pathBytes);

                                bw.Write(cf.OriginalLength);

                                bw.Write(cf.FrequencyTable.Count);
                                foreach (var fkv in cf.FrequencyTable)
                                {
                                    bw.Write(fkv.Key);
                                    bw.Write(fkv.Value);
                                }

                                bw.Write(cf.BitLength);
                                bw.Write(cf.EncodedStream);
                            }
                        }
                    }


                    long originalSize = compressedResults.Values.Sum(cf => (long)cf.OriginalLength);
                    long compressedSize = new FileInfo(outputPath).Length;
                    double ratio = (1.0 - ((double)compressedSize / originalSize)) * 100;


                    Invoke((Action)(() =>
                    {
                        progressBarFiles.Value = 100;
                        MessageBox.Show("Folder compressed successfully ", "Done");

                    }));

                    Invoke((Action)(() =>
                    {
                        MessageBox.Show($"Compression completed:\n{outputPath}\n\n" +
                        $"Original Size: {originalSize} bytes\n" +
                        $"Compressed Size: {compressedSize} bytes\n" +
                        $"Compression Ratio: {ratio:F2}%", "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);

                        progressBarFiles.Value = 0;
                    }));

                }
                catch (OperationCanceledException)
                {
                    Invoke((Action)(() =>
                    {
                        progressBarFiles.Value = 0;
                        MessageBox.Show("The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }));
                }
                finally
                {
                    cts?.Dispose();

                }
            });
        }

        private async void btnDeCompressFolder_Click(object sender, EventArgs e)
        {
            cancelRequested = false;
            progressBarFiles.Value = 0;

            OpenFileDialog ofd = new OpenFileDialog { Filter = "Huffman Archive|*.huffs" };
            if (ofd.ShowDialog() != DialogResult.OK) return;

            FolderBrowserDialog fbd = new FolderBrowserDialog { Description = "Choose a folder to extract the files to" };
            if (fbd.ShowDialog() != DialogResult.OK) return;

            string archivePath = ofd.FileName;
            string extractFolder = fbd.SelectedPath;

            string password = Prompt.ShowDialog("Confirming Your Password: ", "Confirm");
            if (string.IsNullOrWhiteSpace(password)) return;

            btnCancel.Enabled = true;
            btnPause.Enabled = true;

            await Task.Run(() =>
            {
                try
                {
                    using (FileStream fs = File.OpenRead(archivePath))
                    {
                        byte[] header = new byte[7];
                        fs.Read(header, 0, header.Length);
                        string magic = Encoding.UTF8.GetString(header);
                        if (magic != "HUFFENC")
                        {
                            Invoke((Action)(() => MessageBox.Show("Invalid file !", "Error")));
                            progressBarFiles.Value = 0;
                            return;
                        }

                        byte[] salt = new byte[16];
                        fs.Read(salt, 0, salt.Length);

                        Aes aes;
                        try
                        {
                            aes = CreateAes(password, salt);
                        }
                        catch
                        {
                            Invoke((Action)(() => MessageBox.Show("Incorrect Password !", "Error")));
                            progressBarFiles.Value = 0;
                            return;
                        }

                        using (CryptoStream cs = new CryptoStream(fs, aes.CreateDecryptor(), CryptoStreamMode.Read))
                        using (BinaryReader br = new BinaryReader(cs))
                        {
                            int fileCount;
                            try
                            {
                                fileCount = br.ReadInt32();
                            }
                            catch (CryptographicException)
                            {
                                Invoke((Action)(() => MessageBox.Show("The password is incorrect or the file is corrupted.", "Error")));
                                progressBarFiles.Value = 0;
                                return;
                            }

                            var filesData = new List<(string RelativePath, int BitLength, Dictionary<byte, int> Freq, byte[] EncodedData, int OriginalLength)>();

                            for (int i = 0; i < fileCount; i++)
                            {
                                pauseEvent.Wait();
                                if (cancelRequested)
                                {
                                    Invoke((Action)(() =>
                                    {
                                        progressBarFiles.Value = 0;
                                        MessageBox.Show("The operation was cancelled !", "Cancel");
                                    }));
                                    return;
                                }

                                int pathLength = br.ReadInt32();
                                string relativePath = Encoding.UTF8.GetString(br.ReadBytes(pathLength));
                                int originalLength = br.ReadInt32();

                                int freqCount = br.ReadInt32();
                                Dictionary<byte, int> freq = new Dictionary<byte, int>();
                                for (int j = 0; j < freqCount; j++)
                                {
                                    byte b = br.ReadByte();
                                    int count = br.ReadInt32();
                                    freq[b] = count;
                                }

                                int bitLength = br.ReadInt32();
                                int byteLength = (int)Math.Ceiling(bitLength / 8.0);
                                byte[] encoded = br.ReadBytes(byteLength);

                                filesData.Add((relativePath, bitLength, freq, encoded, originalLength));
                            }

                            int processedCount = 0;
                            object progressLock = new object();

                            Parallel.ForEach(filesData, (file, state) =>
                            {
                                if (cancelRequested)
                                {
                                    state.Stop();
                                    return;
                                }

                                List<Node> nodes = file.Freq.Select(kv => new Node { Symbol = kv.Key, Freq = kv.Value }).ToList();
                                while (nodes.Count > 1)
                                {
                                    nodes.Sort();
                                    Node parent = new Node { Left = nodes[0], Right = nodes[1], Freq = nodes[0].Freq + nodes[1].Freq };
                                    nodes.RemoveRange(0, 2);
                                    nodes.Add(parent);
                                }

                                Node root = nodes[0];
                                List<byte> decoded = new List<byte>();
                                Node current = root;

                                for (int b = 0; b < file.BitLength; b++)
                                {
                                    int byteIndex = b / 8;
                                    int bitIndex = 7 - (b % 8);
                                    bool bit = (file.EncodedData[byteIndex] & (1 << bitIndex)) != 0;

                                    current = bit ? current.Right : current.Left;
                                    if (current.IsLeaf)
                                    {
                                        decoded.Add(current.Symbol);
                                        current = root;
                                    }
                                }

                                string fullPath = Path.Combine(extractFolder, file.RelativePath);
                                string dir = Path.GetDirectoryName(fullPath);

                                try
                                {
                                    if (!Directory.Exists(dir))
                                        Directory.CreateDirectory(dir);

                                    if (File.Exists(fullPath))
                                    {
                                        FileAttributes attributes = File.GetAttributes(fullPath);
                                        if ((attributes & FileAttributes.System) == FileAttributes.System ||
                                            (attributes & FileAttributes.Hidden) == FileAttributes.Hidden)
                                        {

                                            return;
                                        }
                                    }

                                    File.WriteAllBytes(fullPath, decoded.ToArray());
                                }
                                catch (UnauthorizedAccessException)
                                {

                                }
                                catch (Exception ex)
                                {
                                    Invoke((Action)(() => MessageBox.Show($"Failed to write file {fullPath}:\n{ex.Message}")));
                                }

                                lock (progressLock)
                                {
                                    processedCount++;
                                    Invoke((Action)(() => UpdateProgress((int)((processedCount / (double)fileCount) * 100))));
                                }
                            });

                            if (!cancelRequested)
                            {
                                Invoke((Action)(() => MessageBox.Show("The folder was successfully decompressed !", "Done")));
                            }
                        }
                    }
                }
                catch (CryptographicException)
                {
                    Invoke((Action)(() => MessageBox.Show("The password is incorrect or the file is corrupted.", "Error")));
                }
                catch (Exception ex)
                {
                    Invoke((Action)(() => MessageBox.Show("Error : " + ex.Message)));
                }
                finally
                {
                    Invoke((Action)(() =>
                    {
                        btnCancel.Enabled = false;
                        btnPause.Enabled = false;
                        cancelRequested = false;
                        pauseEvent.Set();
                        btnPause.Text = "Pause";
                        isPaused = false;
                        progressBarFiles.Value = 0;
                    }));
                }
            });
        }


        // استخراج قائمة أسماء الملفات من الأرشيف (يبقى نفس الشيء تقريبا)
        private List<string> GetFileNamesFromArchive(string archivePath, string password)
        {
            List<string> fileNames = new List<string>();

            try
            {
                using (BinaryReader br = new BinaryReader(File.OpenRead(archivePath)))
                {
                    // قراءة الترويسة والتأكد منها
                    byte[] header = br.ReadBytes(7);
                    if (Encoding.ASCII.GetString(header) != "HUFFENC")
                        throw new Exception("Invalid archive header.");

                    // قراءة الملح (Salt) بطول 16 بايت ثابت
                    byte[] salt = br.ReadBytes(16);

                    using (Aes aes = CreateAes(password, salt))
                    using (CryptoStream cryptoStream = new CryptoStream(br.BaseStream, aes.CreateDecryptor(), CryptoStreamMode.Read))
                    using (MemoryStream ms = new MemoryStream())
                    {
                        cryptoStream.CopyTo(ms);
                        ms.Position = 0;

                        using (BinaryReader decReader = new BinaryReader(ms))
                        {
                            int fileCount = decReader.ReadInt32();

                            for (int i = 0; i < fileCount; i++)
                            {
                                int nameLen = decReader.ReadInt32();
                                string fileName = Encoding.UTF8.GetString(decReader.ReadBytes(nameLen));
                                fileNames.Add(fileName);

                                decReader.ReadInt32(); // OriginalSize
                                int freqCount = decReader.ReadInt32();
                                for (int j = 0; j < freqCount; j++)
                                {
                                    decReader.ReadByte();     // symbol
                                    decReader.ReadInt32();    // freq
                                }
                                int bitLength = decReader.ReadInt32();
                                if (bitLength <= 0)
                                    throw new Exception("Archive corrupted: Invalid bitLength encountered.");

                                int bitBytes = (int)Math.Ceiling(bitLength / 8.0);

                                if (ms.Length - ms.Position < bitBytes)
                                    throw new Exception("Archive appears corrupted: Not enough data to read compressed content.");

                                // اقرأ البيانات بأمان (لتجاوزها هنا فقط)
                                byte[] encodedBytes = decReader.ReadBytes(bitBytes);

                                if (encodedBytes.Length != bitBytes)
                                    throw new Exception("Unexpected end of archive while reading encoded data.");
                            }
                        }
                    }
                }
            }
            catch (CryptographicException)
            {
                throw new Exception("Incorrect password or the archive is corrupted.");
            }
            catch (Exception ex)
            {
                throw new Exception("Error reading the archive: " + ex.Message);
            }

            return fileNames;
        }


        // استخراج ملف واحد من الأرشيف
        private void ExtractSingleFile(string archivePath, string targetFileName, string password, string outputFolder)
        {
            try
            {
                using (BinaryReader br = new BinaryReader(File.OpenRead(archivePath)))
                {
                    // قراءة الترويسة والتأكد منها
                    byte[] header = br.ReadBytes(7);
                    if (Encoding.ASCII.GetString(header) != "HUFFENC")
                        throw new Exception("Invalid archive header.");

                    // قراءة الملح (Salt) بطول 16 بايت ثابت
                    byte[] salt = br.ReadBytes(16);

                    using (Aes aes = CreateAes(password, salt))
                    using (CryptoStream cryptoStream = new CryptoStream(br.BaseStream, aes.CreateDecryptor(), CryptoStreamMode.Read))
                    using (MemoryStream ms = new MemoryStream())
                    {
                        cryptoStream.CopyTo(ms);
                        ms.Position = 0;

                        using (BinaryReader decReader = new BinaryReader(ms))
                        {
                            int fileCount = decReader.ReadInt32();

                            for (int i = 0; i < fileCount; i++)
                            {
                                int nameLen = decReader.ReadInt32();
                                string fileName = Encoding.UTF8.GetString(decReader.ReadBytes(nameLen));
                                int originalSize = decReader.ReadInt32();
                                int freqCount = decReader.ReadInt32();

                                Dictionary<byte, int> freq = new Dictionary<byte, int>();
                                for (int j = 0; j < freqCount; j++)
                                {
                                    byte symbol = decReader.ReadByte();
                                    int symbolFreq = decReader.ReadInt32();
                                    freq[symbol] = symbolFreq;
                                }

                                int bitLength = decReader.ReadInt32();
                                int bitBytes = (int)Math.Ceiling(bitLength / 8.0);
                                byte[] encodedBytes = decReader.ReadBytes(bitBytes);

                                if (fileName != targetFileName)
                                    continue;

                                // بناء شجرة هافمان
                                List<Node> nodes = freq.Select(kv => new Node { Symbol = kv.Key, Freq = kv.Value }).ToList();
                                while (nodes.Count > 1)
                                {
                                    nodes.Sort();
                                    var parent = new Node
                                    {
                                        Left = nodes[0],
                                        Right = nodes[1],
                                        Freq = nodes[0].Freq + nodes[1].Freq
                                    };
                                    nodes.RemoveRange(0, 2);
                                    nodes.Add(parent);
                                }
                                Node root = nodes[0];

                                string bitString = string.Join("", encodedBytes.Select(b => Convert.ToString(b, 2).PadLeft(8, '0')));
                                bitString = bitString.Substring(0, bitLength);

                                List<byte> output = new List<byte>();
                                Node current = root;
                                foreach (char bit in bitString)
                                {
                                    current = (bit == '0') ? current.Left : current.Right;
                                    if (current.Left == null && current.Right == null)
                                    {
                                        output.Add(current.Symbol);
                                        current = root;
                                    }
                                }
                                string outPath = Path.Combine(outputFolder, fileName);
                                File.WriteAllBytes(outPath, output.ToArray());
                                return;
                            }

                            throw new Exception("The requested file was not found in the archive.");
                        }
                    }
                }
            }
            catch (CryptographicException)
            {
                throw new Exception("Incorrect password or the archive is corrupted.");
            }
            catch (Exception ex)
            {
                throw new Exception("Error during file extraction: " + ex.Message);
            }
        }


        private async void btnExtractSingleFile_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "Huffman Archive (*.huffs)|*.huffs", // غير امتداد الملف حسب التنسيق
                Title = "Select the archive "
            };

            if (ofd.ShowDialog() != DialogResult.OK) return;

            string archivePath = ofd.FileName;

            string password = Prompt.ShowDialog("Enter Your Password :", "Password");
            if (string.IsNullOrWhiteSpace(password)) return;

            List<string> filesInArchive;
            try
            {
                filesInArchive = GetFileNamesFromArchive(archivePath, password);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (filesInArchive.Count == 0)
            {
                MessageBox.Show("The archive is empty or invalid!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var selectionForm = new Form6(filesInArchive, this);
            if (selectionForm.ShowDialog() != DialogResult.OK) return;

            string fileNameToExtract = selectionForm.SelectedFileName;
            if (string.IsNullOrEmpty(fileNameToExtract))
            {
                MessageBox.Show("No file was selected!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            FolderBrowserDialog fbd = new FolderBrowserDialog
            {
                Description = "Select folder to save extracted file"
            };
            if (fbd.ShowDialog() != DialogResult.OK) return;

            string outputFolder = fbd.SelectedPath;

           

            //cancelRequested = false;
            progressBarFiles.Value = 0;
            btnCancel.Enabled = true;

            await Task.Run(() =>
            {
                try
                {
                    ExtractSingleFile(archivePath, fileNameToExtract, password, outputFolder);
                    Invoke(new Action(() =>
                    {
                        MessageBox.Show("File extracted:\n" + Path.Combine(outputFolder, fileNameToExtract), "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        progressBarFiles.Value = 100;
                    }));
                }
                catch (Exception ex)
                {
                    Invoke(new Action(() =>
                    {
                        MessageBox.Show(ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }));
                }
                finally
                {
                    Invoke(new Action(() => btnCancel.Enabled = false));
                }

            });
        }


        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            if (cts != null && !cts.IsCancellationRequested)
            {
                cts.Cancel();
                cancelRequested = true;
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

        
    }
}
