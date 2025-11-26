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

        private async void btnExtractSingleFile_Click(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "Huffman Archive (*.huffs)|*.huffs",
                Title = "اختر أرشيف الضغط"
            };

            if (ofd.ShowDialog() != DialogResult.OK) return;

            string archivePath = ofd.FileName;

            List<string> filesInArchive = GetFileNamesFromArchive(archivePath);
            if (filesInArchive.Count == 0)
            {
                MessageBox.Show("الأرشيف فارغ أو غير صالح", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // فتح نافذة اختيار الملف
            var selectionForm = new Form6(filesInArchive);
            if (selectionForm.ShowDialog() != DialogResult.OK) return;

            string fileNameToExtract = selectionForm.SelectedFileName;
            if (string.IsNullOrEmpty(fileNameToExtract))
            {
                MessageBox.Show("لم يتم اختيار ملف", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            FolderBrowserDialog fbd = new FolderBrowserDialog
            {
                Description = "اختر مجلد حفظ الملف المستخرج"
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

                    Invoke(new Action(() =>
                    {
                        MessageBox.Show(" :تم استخراج الملف بنجاح\n" + Path.Combine(outputFolder, fileNameToExtract), "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        progressBarFiles.Value = 100;
                    }));
                }
                catch (Exception ex)
                {
                    Invoke(new Action(() =>
                    {
                        MessageBox.Show(":خطأ أثناء استخراج الملف\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }));
                }
                finally
                {
                    Invoke(new Action(() => btnCancel.Enabled = false));
                }
            });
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
                Filter = "Huffman Archive (*.huffs)|*.huffs",
                Title = "احفظ الملف المضغوط"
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

            await Task.Run(() =>
            {
                try
                {
                    using (BinaryWriter bw = new BinaryWriter(File.Create(outputFile)))
                    {
                        bw.Write(ofd.FileNames.Length);
                        byte[] salt = GenerateRandomBytes(16);
                        bw.Write(salt.Length);
                        bw.Write(salt);

                        using (Aes aes = CreateAes(password, salt))
                        using (CryptoStream cryptoStream = new CryptoStream(bw.BaseStream, aes.CreateEncryptor(), CryptoStreamMode.Write))
                        using (BinaryWriter encWriter = new BinaryWriter(cryptoStream))
                        {
                            int fileIndex = 0;

                            foreach (string file in ofd.FileNames)
                            {
                                pauseEvent.Wait();
                                if (token.IsCancellationRequested || cancelRequested)
                                    throw new OperationCanceledException();

                                byte[] inputBytes = File.ReadAllBytes(file);
                                var freq = inputBytes.GroupBy(b => b).ToDictionary(g => g.Key, g => g.Count());
                                List<Node> nodes = freq.Select(kv => new Node { Symbol = kv.Key, Freq = kv.Value }).ToList();
                                if (nodes.Count <= 1) continue;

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

                                string fileName = Path.GetFileName(file);
                                byte[] fileNameBytes = Encoding.UTF8.GetBytes(fileName);

                                encWriter.Write(fileNameBytes.Length);
                                encWriter.Write(fileNameBytes);
                                encWriter.Write(inputBytes.Length);
                                encWriter.Write(freq.Count);
                                foreach (var kv in freq)
                                {
                                    encWriter.Write(kv.Key);
                                    encWriter.Write(kv.Value);
                                }
                                encWriter.Write(bitString.Length);
                                encWriter.Write(outputData.ToArray());

                                fileIndex++;
                                int progress = (int)((fileIndex / (double)ofd.FileNames.Length) * 100);
                                Invoke((Action)(() => UpdateProgress(progress)));
                            }
                        }
                    }

                    Invoke((Action)(() =>
                    {
                        MessageBox.Show("تم ضغط الملفات بنجاح", "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        progressBarFiles.Value = 0;
                    }));
                }
                catch (OperationCanceledException)
                {
                    Invoke((Action)(() =>
                    {
                        MessageBox.Show("تم إلغاء عملية الضغط", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        progressBarFiles.Value = 0;
                    }));
                }
                catch (Exception ex)
                {
                    Invoke((Action)(() =>
                    {
                        MessageBox.Show(" :حدث خطأ أثناء الضغط\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
            });
        }
          List<string> GetFileNamesFromArchive(string archivePath)
          {
              List<string> fileNames = new List<string>();

              using (BinaryReader br = new BinaryReader(File.OpenRead(archivePath)))
              {
                  int fileCount = br.ReadInt32();

                  for (int i = 0; i < fileCount; i++)
                  {
                      int nameLen = br.ReadInt32();
                      string fileName = Encoding.UTF8.GetString(br.ReadBytes(nameLen));
                      fileNames.Add(fileName);

                      int originalSize = br.ReadInt32();
                      int freqCount = br.ReadInt32();

                      // تجاوز جدول الترددات
                      for (int j = 0; j < freqCount; j++)
                      {
                          br.ReadByte();    // رمز البايت
                          br.ReadInt32();   // تكرار البايت
                      }

                      int bitLength = br.ReadInt32();
                      int bitBytes = (int)Math.Ceiling(bitLength / 8.0);

                      // تجاوز بيانات الملف المضغوط
                      br.BaseStream.Seek(bitBytes, SeekOrigin.Current);
                  }
              }

              return fileNames;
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
                            MessageBox.Show("تم فك ضغط الملفات جميعاً\n" + outputFolder, "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            progressBarFiles.Value = 0;
                        }));
                    }
                }
                catch (Exception ex)
                {
                    Invoke((Action)(() =>
                    {
                        MessageBox.Show(" :حدث خطأ أثناء فك الضغط\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

        private void ExtractSingleFile(string archivePath, string targetFileName, string outputFolder)
        {
            using (BinaryReader br = new BinaryReader(File.OpenRead(archivePath)))
            {
                int fileCount = br.ReadInt32();

                for (int i = 0; i < fileCount; i++)
                {
                    int nameLen = br.ReadInt32();
                    string fileName = Encoding.UTF8.GetString(br.ReadBytes(nameLen));
                    int originalSize = br.ReadInt32();
                    int freqCount = br.ReadInt32();

                    Dictionary<byte, int> freq = new Dictionary<byte, int>();
                    for (int j = 0; j < freqCount; j++)
                    {
                        byte symbol = br.ReadByte();
                        int symbolFreq = br.ReadInt32();
                        freq[symbol] = symbolFreq;
                    }

                    int bitLength = br.ReadInt32();
                    int bitBytes = (int)Math.Ceiling(bitLength / 8.0);

                    if (fileName != targetFileName)
                    {
                        // تخطي بيانات هذا الملف لأنه غير مطلوب
                        br.BaseStream.Seek(bitBytes, SeekOrigin.Current);
                    }
                    else
                    {
                        // هذا هو الملف المطلوب فك ضغطه
                        byte[] encodedBytes = br.ReadBytes(bitBytes);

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

                        // حفظ الملف المفكوك
                        string outPath = Path.Combine(outputFolder, fileName);
                        File.WriteAllBytes(outPath, output.ToArray());

                        // انتهينا من استخراج الملف المطلوب
                        break;
                    }
                }
            }
        }



        private void btnCancel_Click(object sender, EventArgs e)
        {
            if (cts != null && !cts.IsCancellationRequested)
            {
                btnCancel.Enabled = false;

                cts.Cancel(); // إشارة الإلغاء
                pauseEvent.Set(); // استئناف إذا كان متوقفًا لكي يُكمل وينسحب

                Invoke((Action)(() => {
                    progressBarFiles.Value = 0; // تصفير فوري
                }));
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
