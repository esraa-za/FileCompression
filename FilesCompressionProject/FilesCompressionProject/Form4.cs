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
using static FilesCompressionProject.Form3;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace FilesCompressionProject
{
    public partial class Form4 : Form
    {

        private readonly object locker = new object();
        private volatile bool cancelRequested = false;

        private bool isPaused = false;

        private ManualResetEventSlim pauseEvent;

        public Form4()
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

        private class HuffmanNode
        {
            public byte Symbol;
            public HuffmanNode Left;
            public HuffmanNode Right;
            public bool IsLeaf => Left == null && Right == null;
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
            return aes;
        }

        private static byte[] GenerateRandomBytes(int length)
        {
            byte[] bytes = new byte[length];
            using (var rng = new RNGCryptoServiceProvider())
                rng.GetBytes(bytes);
            return bytes;
        }

        CancellationTokenSource cts;
        private async void btnCompressFiles_Click(object sender, EventArgs e)
        {
             OpenFileDialog ofd = new OpenFileDialog
             {
                 Multiselect = true,
                 Filter = "All files (*.*)|*.*"
             };

             if (ofd.ShowDialog() != DialogResult.OK || ofd.FileNames.Length == 0)
                 return;

             SaveFileDialog sfd = new SaveFileDialog
             {
                 Filter = "Huffman Archive|*.huffmulti",
                 Title = "Save the compressed file",
                 FileName = "archive.huffmulti"
             };

             if (sfd.ShowDialog() != DialogResult.OK)
                 return;

             string password = Prompt.ShowDialog("Enter Your Password :", "Password");
             if (string.IsNullOrEmpty(password))
             {
                 MessageBox.Show("Please Enter Your Password !", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                 return;
             }

             string outputFile = sfd.FileName;

             cts = new CancellationTokenSource();
             CancellationToken token = cts.Token;
             cancelRequested = false;
             pauseEvent.Set();
             progressBarFiles.Value = 0;
             btnCancel.Enabled = true;
             btnPause.Enabled = true;

             try
             {
                 // كل مهمة لضغط ملف واحد
                 var compressionTasks = ofd.FileNames.Select(file => Task.Run(() =>
                 {
                     pauseEvent.Wait();
                     if (token.IsCancellationRequested || cancelRequested)
                         throw new OperationCanceledException();

                     byte[] inputBytes = File.ReadAllBytes(file);
                     var freq = inputBytes
                     .GroupBy(b => b)
                     .ToDictionary(g => g.Key, g => g.Count());
                     List<Node> nodes = freq.Select(kv => new Node { Symbol = kv.Key, Freq = kv.Value }).ToList();
                     if (nodes.Count <= 1) return null; // تجاهل الملفات الفارغة أو ذات رمز واحد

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

                     var root = nodes[0];
                     var codeMap = new Dictionary<byte, string>();
                     GenerateCodeMap(root, "", codeMap);

                     StringBuilder bitBuilder = new StringBuilder();
                     foreach (byte b in inputBytes)
                         bitBuilder.Append(codeMap[b]);

                     string bitString = bitBuilder.ToString();
                     List<byte> outputData = new List<byte>();
                     for (int i = 0; i < bitString.Length; i += 8)
                     {
                         string byteStr = bitString.Substring(i, Math.Min(8, bitString.Length - i)).PadRight(8, '0');
                         outputData.Add(Convert.ToByte(byteStr, 2));
                     }

                     return new
                     {
                         FileName = Path.GetFileName(file),
                         InputLength = inputBytes.Length,
                         Frequency = freq,
                         BitStringLength = bitString.Length,
                         CompressedData = outputData.ToArray()
                     };
                 }, token)).ToArray();

                 // انتظر اكتمال كل المهام
                 var results = await Task.WhenAll(compressionTasks);

                 // تحقق من الإلغاء
                 token.ThrowIfCancellationRequested();

                 // كتابة الملف المضغوط النهائي - في Thread واحد فقط
                 using (BinaryWriter bw = new BinaryWriter(File.Create(outputFile)))
                 {
                     int validFilesCount = results.Count(r => r != null);
                     bw.Write(validFilesCount);

                     byte[] salt = GenerateRandomBytes(16);
                     bw.Write(salt.Length);
                     bw.Write(salt);

                     using (Aes aes = CreateAes(password, salt))
                     using (CryptoStream cryptoStream = new CryptoStream(bw.BaseStream, aes.CreateEncryptor(), CryptoStreamMode.Write))
                     using (BinaryWriter encWriter = new BinaryWriter(cryptoStream))
                     {
                         int fileIndex = 0;
                         foreach (var result in results)
                         {
                             if (result == null) continue; // تجاهل الملفات الفارغة أو غير الصالحة

                             pauseEvent.Wait();
                             if (token.IsCancellationRequested || cancelRequested)
                                 throw new OperationCanceledException();


                             byte[] fileNameBytes = Encoding.UTF8.GetBytes(result.FileName);
                             encWriter.Write(fileNameBytes.Length);
                             encWriter.Write(fileNameBytes);
                             encWriter.Write(result.InputLength);
                             encWriter.Write(result.Frequency.Count);
                             foreach (var kv in result.Frequency)
                             {
                                 encWriter.Write(kv.Key);
                                 encWriter.Write(kv.Value);
                             }
                             encWriter.Write(result.BitStringLength);
                             encWriter.Write(result.CompressedData);

                             fileIndex++;
                             int progress = (int)((fileIndex / (double)validFilesCount) * 100);
                             Invoke((Action)(() => UpdateProgress(progress)));
                         }
                     }
                 }

                 // long originalSize = inputBytes.Length;
                 long originalSize = results.Where(r => r != null).Sum(r => (long)r.InputLength);

                 long compressedSize = new FileInfo(outputFile).Length;
                 double ratio = (1.0 - ((double)compressedSize / originalSize)) * 100;


                 Invoke((Action)(() =>
                 {
                     progressBarFiles.Value = 100;
                     MessageBox.Show("Files compressed successfully ", "Done");

                 }));

                 Invoke((Action)(() =>
                 {
                     MessageBox.Show($"Compression completed:\n{outputFile}\n\n" +
                     $"Original Size: {originalSize} bytes\n" +
                     $"Compressed Size: {compressedSize} bytes\n" +
                     $"Compression Ratio: {ratio:F2}%", "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);

                     progressBarFiles.Value = 100;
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
                 Invoke((Action)(() =>
                 {
                     btnCancel.Enabled = false;
                     btnPause.Enabled = false;
                     btnPause.Text = "Pause";
                     isPaused = false;
                     progressBarFiles.Value = 0;
                 }));
                 cts?.Dispose();
             }
        }


      
          private async void btnDeCompressFiles_Click(object sender, EventArgs e)
          {

            if (openFileDialog1.ShowDialog() != DialogResult.OK)
                return;

            string password = Prompt.ShowDialog("Confirming Your Password :", "Confirm");
            if (string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Please Enter Your Password", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string inputFile = openFileDialog1.FileName;
            string outputFolder = Path.Combine(Path.GetDirectoryName(inputFile), "DecompressedFiles");
            Directory.CreateDirectory(outputFolder);

            cts = new CancellationTokenSource();
            CancellationToken token = cts.Token;
            cancelRequested = false;
            pauseEvent.Set();
            btnCancel.Enabled = true;
            progressBarFiles.Value = 0;

            await Task.Run(() =>
            {
                try
                {
                    using (BinaryReader br = new BinaryReader(File.OpenRead(inputFile)))
                    {
                        int fileCount = br.ReadInt32();
                        int saltLen = br.ReadInt32();
                        byte[] salt = br.ReadBytes(saltLen);

                        using (Aes aes = CreateAes(password, salt))
                        using (CryptoStream cryptoStream = new CryptoStream(br.BaseStream, aes.CreateDecryptor(), CryptoStreamMode.Read))
                        using (BinaryReader decReader = new BinaryReader(cryptoStream))
                        {
                            for (int f = 0; f < fileCount; f++)
                            {

                                pauseEvent.Wait();
                                if (token.IsCancellationRequested || cancelRequested)
                                    throw new OperationCanceledException();


                                int nameLen = decReader.ReadInt32();
                                string fileName = Encoding.UTF8.GetString(decReader.ReadBytes(nameLen));
                                int originalSize = decReader.ReadInt32();
                                int freqCount = decReader.ReadInt32();

                                Dictionary<byte, int> freq = new Dictionary<byte, int>();
                                for (int i = 0; i < freqCount; i++)
                                {
                                    byte symbol = decReader.ReadByte();
                                    int symbolFreq = decReader.ReadInt32();
                                    freq[symbol] = symbolFreq;
                                }

                                List<Node> nodes = freq.Select(kv => new Node { Symbol = kv.Key, Freq = kv.Value }).ToList();
                                while (nodes.Count > 1)
                                {
                                    nodes.Sort();
                                    var parent = new Node
                                    {
                                        Freq = nodes[0].Freq + nodes[1].Freq,
                                        Left = nodes[0],
                                        Right = nodes[1]
                                    };
                                    nodes.RemoveRange(0, 2);
                                    nodes.Add(parent);
                                }

                                Node root = nodes[0];
                                int bitLength = decReader.ReadInt32();
                                int bitBytes = (int)Math.Ceiling(bitLength / 8.0);
                                byte[] encodedBytes = decReader.ReadBytes(bitBytes);

                                if (token.IsCancellationRequested || cancelRequested)
                                    throw new OperationCanceledException();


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

                                Invoke((Action)(() =>
                                {
                                    int progress = (int)(((f + 1) / (double)fileCount) * 100);
                                    UpdateProgress(progress);
                                }));
                            }
                        }

                        Invoke((Action)(() =>
                        {
                            MessageBox.Show("All files have been decompressed\n" + outputFolder, "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            progressBarFiles.Value = 0;
                        }));
                    }
                }

                catch (OperationCanceledException)
                {
                    Invoke((Action)(() =>
                    {
                        MessageBox.Show("The operation was cancelled!", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        progressBarFiles.Value = 0;
                    }));
                }


                catch (Exception ex)
                {
                    Invoke((Action)(() =>
                    {
                        MessageBox.Show(" Error occurred while Decompressing\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        progressBarFiles.Value = 0;
                    }));
                }
                finally
                {
                    Invoke((Action)(() =>
                    {
                        btnCancel.Enabled = false;
                        progressBarFiles.Value = 0;
                    }));
                }
            });
        }



        // دالة استخراج أسماء الملفات مع التحقق من كلمة المرور وسلامة الأرشيف
        List<string> GetFileNamesFromArchive(string archivePath, string password)
        {
            List<string> fileNames = new List<string>();

            try
            {
                using (BinaryReader br = new BinaryReader(File.OpenRead(archivePath)))
                {
                    int fileCount = br.ReadInt32();
                    int saltLen = br.ReadInt32();
                    byte[] salt = br.ReadBytes(saltLen);

                    using (Aes aes = CreateAes(password, salt))
                    using (CryptoStream cryptoStream = new CryptoStream(br.BaseStream, aes.CreateDecryptor(), CryptoStreamMode.Read))
                    using (MemoryStream ms = new MemoryStream())
                    {
                        cryptoStream.CopyTo(ms);
                        ms.Position = 0;
                        using (BinaryReader decReader = new BinaryReader(ms))
                        {
                            for (int i = 0; i < fileCount; i++)
                            {
                                int nameLen = decReader.ReadInt32();
                                string fileName = Encoding.UTF8.GetString(decReader.ReadBytes(nameLen));
                                fileNames.Add(fileName);

                                decReader.ReadInt32(); // OriginalSize
                                int freqCount = decReader.ReadInt32();
                                for (int j = 0; j < freqCount; j++)
                                {
                                    decReader.ReadByte();
                                    decReader.ReadInt32();
                                }
                                int bitLength = decReader.ReadInt32();
                                int bitBytes = (int)Math.Ceiling(bitLength / 8.0);
                                decReader.ReadBytes(bitBytes);
                            }
                        }
                    }
                }
            }
            catch (CryptographicException)
            {
                throw new Exception("Incorrect password or the archive is corrupted .");
            }
            catch (Exception ex)
            {
                throw new Exception("Error reading the archive : " + ex.Message);
            }

            return fileNames;
        }


        // دالة استخراج ملف واحد مع التحقق من كلمة المرور وسلامة الأرشيف وترتيب القراءة
        void ExtractSingleFile(string archivePath, string targetFileName, string password, string outputFolder)
        {
            try
            {
                using (BinaryReader br = new BinaryReader(File.OpenRead(archivePath)))
                {
                    int fileCount = br.ReadInt32();
                    int saltLen = br.ReadInt32();
                    byte[] salt = br.ReadBytes(saltLen);

                    using (Aes aes = CreateAes(password, salt))
                    using (CryptoStream cryptoStream = new CryptoStream(br.BaseStream, aes.CreateDecryptor(), CryptoStreamMode.Read))
                    using (MemoryStream ms = new MemoryStream())
                    {
                        cryptoStream.CopyTo(ms);
                        ms.Position = 0;
                        using (BinaryReader decReader = new BinaryReader(ms))
                        {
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

                            throw new Exception("The requested file was not found in the archive .");
                        }
                    }
                }
            }
            catch (CryptographicException)
            {
                throw new Exception("Incorrect password or the archive is corrupted .");
            }
            catch (Exception ex)
            {
                throw new Exception("Error during file extraction : " + ex.Message);
            }
        }



        private async void btnExtractSingleFile_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "Huffman Archive |*.huffmulti",
                Title = "Select the compressed archive"
            };

            if (ofd.ShowDialog() != DialogResult.OK) return;
            string archivePath = ofd.FileName;

            string password = Prompt.ShowDialog("Enter password:", "Password");
            if (string.IsNullOrEmpty(password)) return;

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


        private void btnBack_Click(object sender, EventArgs e)
        {
   
            cancelRequested = true;
     
            pauseEvent.Set();
       
            btnCancel.Enabled = false;
            btnPause.Enabled = false;
       
            progressBarFiles.Value = 0;

       
            this.Close();
            Form2 f2 = new Form2();
            f2.Show();
        }

         private void btnCancel_Click(object sender, EventArgs e)
        {
            if (cts != null && !cts.IsCancellationRequested)
            {
                cts.Cancel();
                cancelRequested = true; 
            }
        }

        
        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();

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
