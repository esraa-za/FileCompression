using Microsoft.VisualBasic;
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
using System.Xml.Linq;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace FilesCompressionProject
{
    public partial class Form3 : Form
    {
        private readonly object locker = new object();

        private volatile bool cancelRequested = false;
        private bool isPaused = false;

        private ManualResetEventSlim pauseEvent;

        public Form3()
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
                if (value >= progressBarFile.Minimum && value <= progressBarFile.Maximum)
                    progressBarFile.Value = value;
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

        private async void btnCompressOneFile_Click(object sender, EventArgs e)
        {
            cancelRequested = false;
            pauseEvent.Set(); // تأكد من أن العملية غير متوقفة
            progressBarFile.Value = 0;

            if (openFileDialog1.ShowDialog() != DialogResult.OK) return;

            string inputFile = openFileDialog1.FileName;
            string outputFile = Path.ChangeExtension(inputFile, ".huff");

            string password = Prompt.ShowDialog(" Enter Your Password :", "Password");
            if (string.IsNullOrWhiteSpace(password)) return;

            MessageBox.Show(" Compressing, please wait ... ", "Compress File", MessageBoxButtons.OK, MessageBoxIcon.Information);

            btnPause.Enabled = true;
            btnCancel.Enabled = true;

            await Task.Run(async () =>
            {
                try
                {
                    byte[] inputBytes = File.ReadAllBytes(inputFile);
                    Dictionary<byte, int> freq = inputBytes
                        .GroupBy(b => b)
                        .ToDictionary(g => g.Key, g => g.Count());

                    List<Node> nodes = freq.Select(kv => new Node { Symbol = kv.Key, Freq = kv.Value }).ToList();

                    if (nodes.Count <= 1)
                    {
                        Invoke((Action)(() =>
                        {
                            MessageBox.Show(nodes.Count == 0 ? " Only one symbol !" : " The file is empty");
                            progressBarFile.Value = 0;
                        }));
                        return;
                    }

                    while (nodes.Count > 1)
                    {
                        pauseEvent.Wait();
                        if (cancelRequested)
                        {
                            Invoke((Action)(() =>
                            {
                                MessageBox.Show("The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                progressBarFile.Value = 0;
                            }));
                            return;
                        }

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

                    int totalLength = inputBytes.Length;
                    int chunkSize = totalLength / Environment.ProcessorCount;
                    if (chunkSize == 0) chunkSize = totalLength; // حالة الملف الصغير جدا

                    // تقسيم البيانات إلى أجزاء للمعالجة المتوازية
                    var tasks = new List<Task<string>>();
                    for (int i = 0; i < totalLength; i += chunkSize)
                    {
                        int start = i;
                        int length = Math.Min(chunkSize, totalLength - start);

                        tasks.Add(Task.Run(() =>
                        {
                            StringBuilder sb = new StringBuilder();
                            for (int j = start; j < start + length; j++)
                            {
                                pauseEvent.Wait();
                                if (cancelRequested)
                                    throw new OperationCanceledException();

                                sb.Append(codeMap[inputBytes[j]]);
                            }
                            return sb.ToString();
                        }));
                    }

                    // انتظر كل المهام حتى تكتمل واجمع النتائج
                    string[] results = await Task.WhenAll(tasks);
                    string bitString = string.Concat(results);

                    List<byte> outputData = new List<byte>();
                    int count = 0;
                    int total = bitString.Length;

                    for (int i = 0; i < bitString.Length; i += 8)
                    {
                        pauseEvent.Wait();
                        if (cancelRequested)
                        {
                            Invoke((Action)(() =>
                            {
                                MessageBox.Show("The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                progressBarFile.Value = 0;
                            }));
                            return;
                        }

                        string byteStr = bitString.Substring(i, Math.Min(8, bitString.Length - i)).PadRight(8, '0');
                        outputData.Add(Convert.ToByte(byteStr, 2));

                        count += 8;
                        int progress = 50 + (int)((count / (double)total) * 50);
                        UpdateProgress(progress);
                    }

                    byte[] salt = GenerateRandomBytes(16);
                    Aes aes = CreateAes(password, salt);

                    using (FileStream fs = File.Create(outputFile))
                    {
                        byte[] header = Encoding.UTF8.GetBytes("HUFFENC");
                        fs.Write(header, 0, header.Length);
                        fs.Write(salt, 0, salt.Length);

                        using (CryptoStream cs = new CryptoStream(fs, aes.CreateEncryptor(), CryptoStreamMode.Write))
                        using (BinaryWriter bw = new BinaryWriter(cs))
                        {
                            string fileNameOnly = Path.GetFileName(inputFile);
                            bw.Write(fileNameOnly.Length);
                            bw.Write(fileNameOnly.ToCharArray());

                            bw.Write(freq.Count);
                            foreach (var kv in freq)
                            {
                                bw.Write(kv.Key);
                                bw.Write(kv.Value);
                            }

                            bw.Write(bitString.Length);
                            bw.Write(outputData.ToArray());
                        }
                    }

                    long originalSize = inputBytes.Length;
                    long compressedSize = new FileInfo(outputFile).Length;
                    double ratio = (1.0 - ((double)compressedSize / originalSize)) * 100;


                    Invoke((Action)(() =>
                    {
                        progressBarFile.Value = 0;
                        MessageBox.Show("File compressed successfully ", "Done");

                    }));

                    Invoke((Action)(() =>
                    {
                        MessageBox.Show($"Compression completed: \n{outputFile}\n " +
                                        $" The Orginal Size: {originalSize} Byte\n" +
                                        $" The Size After Compression: {compressedSize} Byte\n" +
                                        $" The Compression Ratio: {ratio:F2}% ");
                        progressBarFile.Value = 100;
                    }));

                }
                catch (OperationCanceledException)
                {
                    Invoke((Action)(() =>
                    {
                        MessageBox.Show("The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        progressBarFile.Value = 0;
                    }));
                }
                catch (Exception ex)
                {
                    Invoke((Action)(() =>
                    {
                        MessageBox.Show("Error " + ex.Message, "", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        progressBarFile.Value = 0;
                    }));
                }
                finally
                {
                    Invoke(new Action(() =>
                    {
                        btnCancel.Enabled = false;
                        btnPause.Enabled = false;
                        cancelRequested = false;
                        pauseEvent.Set(); // تأكد أنه مفعّل للاستئناف
                        btnPause.Text = "Pause";
                        isPaused = false;
                        progressBarFile.Value = 0;
                    }));
                }
            });

        }
        private async void btnDeCompressOneFile_Click(object sender, EventArgs e)
        {
            cancelRequested = false;
            pauseEvent.Set();
            progressBarFile.Value = 0;

            if (openFileDialog1.ShowDialog() != DialogResult.OK) return;

            string compressedFile = openFileDialog1.FileName;


            MessageBox.Show("Decompressing ...", "Decompress File", MessageBoxButtons.OK, MessageBoxIcon.Information);

            btnPause.Enabled = true;
            btnCancel.Enabled = true;

            await Task.Run(() =>
            {
                string decompressedFile = null;
                try
                {
                    using (FileStream fs = File.OpenRead(compressedFile))
                    using (BinaryReader br = new BinaryReader(fs))
                    {
                        byte[] header = br.ReadBytes(7);
                        if (Encoding.UTF8.GetString(header) != "HUFFENC")
                        {
                            Invoke((Action)(() =>
                            {
                                MessageBox.Show(" The file is not compressed using this program !", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                progressBarFile.Value = 0;
                            }));
                            return;
                        }

                        byte[] salt = br.ReadBytes(16);

                        string password = Prompt.ShowDialog("Confirming Your Password :", "Confirm");
                        if (string.IsNullOrWhiteSpace(password))
                        {
                            Invoke((Action)(() =>
                            {
                                MessageBox.Show("Please Enter a correct Password!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                progressBarFile.Value = 0;
                            }));
                            return;
                        }

                        Aes aes = CreateAes(password, salt);

                        using (CryptoStream cs = new CryptoStream(fs, aes.CreateDecryptor(), CryptoStreamMode.Read))
                        using (BinaryReader decryptReader = new BinaryReader(cs))
                        {
                            int fileNameLength = decryptReader.ReadInt32();
                            string originalFileName = new string(decryptReader.ReadChars(fileNameLength));

                            string outputDirectory = Path.GetDirectoryName(compressedFile);

                          //  string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(originalFileName);
                          //  string extension = Path.GetExtension(originalFileName);
                         //   string newFileName = fileNameWithoutExtension + extension ;
                            decompressedFile = Path.Combine(outputDirectory, originalFileName);

                            //decompressedFile = Path.Combine(outputDirectory, originalFileName);

                            int symbolCount = decryptReader.ReadInt32();
                            Dictionary<byte, int> freq = new Dictionary<byte, int>();
                            for (int i = 0; i < symbolCount; i++)
                            {
                                byte symbol = decryptReader.ReadByte();
                                int symbolFreq = decryptReader.ReadInt32();
                                freq[symbol] = symbolFreq;
                            }

                            List<Node> nodes = freq.Select(kv => new Node { Symbol = kv.Key, Freq = kv.Value }).ToList();

                            if (nodes.Count == 0)
                            {
                                Invoke((Action)(() =>
                                {
                                    MessageBox.Show("The compressed file is empty or invalid !");
                                    progressBarFile.Value = 0;
                                }));
                                return;
                            }

                            while (nodes.Count > 1)
                            {
                                pauseEvent.Wait();
                                if (cancelRequested)
                                {
                                    Invoke((Action)(() =>
                                    {
                                        MessageBox.Show("The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                        progressBarFile.Value = 0;
                                    }));
                                    return;
                                }

                                nodes.Sort();
                                Node parent = new Node
                                {
                                    Freq = nodes[0].Freq + nodes[1].Freq,
                                    Left = nodes[0],
                                    Right = nodes[1]
                                };
                                nodes.RemoveRange(0, 2);
                                nodes.Add(parent);
                            }

                            Node root = nodes[0];

                            int bitLength = decryptReader.ReadInt32();
                            List<byte> bytes = new List<byte>();

                            int b;
                            while ((b = decryptReader.BaseStream.ReadByte()) != -1)
                            {
                                pauseEvent.Wait();
                                if (cancelRequested)
                                {
                                    Invoke((Action)(() =>
                                    {
                                        MessageBox.Show("The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                        progressBarFile.Value = 0;
                                    }));
                                    return;
                                }
                                bytes.Add((byte)b);
                            }

                            string bitString = string.Join("", bytes.Select(bt =>
                                Convert.ToString(bt, 2).PadLeft(8, '0')));
                            bitString = bitString.Substring(0, bitLength);

                            List<byte> output = new List<byte>();
                            Node current = root;
                            int count = 0;

                            foreach (char bit in bitString)
                            {
                                pauseEvent.Wait();
                                if (cancelRequested)
                                {
                                    Invoke((Action)(() =>
                                    {
                                        MessageBox.Show("The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                        progressBarFile.Value = 0;
                                    }));
                                    return;
                                }
                                current = (bit == '0') ? current.Left : current.Right;
                                if (current.Left == null && current.Right == null)
                                {
                                    output.Add(current.Symbol);
                                    current = root;
                                }

                                count++;
                                if (count % 1000 == 0 || count == bitString.Length)
                                    UpdateProgress(70 + (int)((count / (double)bitString.Length) * 30));
                            }

                            File.WriteAllBytes(decompressedFile, output.ToArray());

                            Invoke((Action)(() =>
                            {
                                MessageBox.Show(" Decompression succeeded to :\n" + decompressedFile, "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                progressBarFile.Value = 100;
                            }));
                        }
                    }
                }
                catch (CryptographicException)
                {
                    Invoke((Action)(() =>
                    {
                        MessageBox.Show("Your Password Incorrect !", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        progressBarFile.Value = 0;
                    }));
                }
                catch (Exception ex)
                {
                    Invoke((Action)(() =>
                    {
                        MessageBox.Show(" Error occurred while decompressing !\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        progressBarFile.Value = 0;
                    }));
                }
                finally
                {
                    Invoke(new Action(() =>
                    {
                        btnCancel.Enabled = false;
                        btnPause.Enabled = false;
                        cancelRequested = false;
                        pauseEvent.Set();
                        btnPause.Text = "Pause";
                        isPaused = false;
                        progressBarFile.Value = 0;


                    }));
                }
            });
        }
        private void btnCancel_Click(object sender, EventArgs e)
        {
            cancelRequested = true;
            btnCancel.Enabled = false;
            Invoke((Action)(() => {
                progressBarFile.Value = 0;
              
                pauseEvent.Set();
            }));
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
            progressBarFile.Value = 0;

            // إغلاق النموذج الحالي وفتح النموذج السابق
            this.Close();
            Form2 f2 = new Form2();
            f2.Show();


        }

        private void Form3_Load(object sender, EventArgs e)
        {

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
