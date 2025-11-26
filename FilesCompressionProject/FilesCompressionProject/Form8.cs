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
    public partial class Form8 : Form
    {
        private readonly object locker = new object();

        private volatile bool cancelRequested = false;
        private bool isPaused = false;

        private ManualResetEventSlim pauseEvent;
        private string archivePassword = null;

        public Form8()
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
        private void UpdateProgress(int current, int total, int maxPercent = 100, int offset = 0)
        {
            int percent = offset + (int)((current / (double)total) * maxPercent);
            Invoke((Action)(() => progressBarFile.Value = Math.Min(percent, 100)));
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
                        MessageBox.Show("The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                        progressBarFile.Value = 0;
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

        private void btnCompressOneFile_Click(object sender, EventArgs e)
        {
            cancelRequested = false;
            pauseEvent.Set();
            progressBarFile.Value = 0;

            OpenFileDialog ofd = new OpenFileDialog();
            if (ofd.ShowDialog() != DialogResult.OK) return;

            string inputFile = ofd.FileName;
            string outputFile = Path.ChangeExtension(inputFile, ".sf");
            
            isPaused = false;
           

            string password = Prompt.ShowDialog(" Enter Your Password :", "Password");
            if (string.IsNullOrWhiteSpace(password)) return;

            MessageBox.Show(" Compressing... ", "Compress File", MessageBoxButtons.OK, MessageBoxIcon.Information);

            archivePassword = password;

            btnPause.Enabled = true;
            btnCancel.Enabled = true;

            Task.Run(() =>
            {
                try
                {
                    byte[] inputBytes = File.ReadAllBytes(inputFile);
                    if (inputBytes.Length == 0) return;

                    int originalSize = inputBytes.Length;

                    var freq = inputBytes
                    .GroupBy(b => b)
                    .ToDictionary(g => g.Key, g => g.Count());

                    var sorted = freq.OrderByDescending(kv => kv.Value).Select(kv => new SymbolFreq { Symbol = kv.Key, Frequency = kv.Value }).ToList();
                    var codeTable = new Dictionary<byte, string>();
                    BuildShannonFanoCode(sorted, codeTable, "");

                    StringBuilder bits = new StringBuilder();
                    for (int i = 0; i < inputBytes.Length; i++)
                    {
                        if (cancelRequested)
                        {
                            Invoke((Action)(() =>
                            {
                                MessageBox.Show("The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                progressBarFile.Value = 0;
                            }));
                            return;

                        }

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
                            bits.Append(codeTable[inputBytes[i]]);
                        if (i % 1000 == 0) UpdateProgress(i, inputBytes.Length, 50);
                    }

                    string bitString = bits.ToString();
                    int bitLen = bitString.Length;
                    List<byte> encoded = new List<byte>();

                    for (int i = 0; i < bitString.Length; i += 8)
                    {
                        if (cancelRequested)
                        {
                            Invoke((Action)(() =>
                            {
                                MessageBox.Show("The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                progressBarFile.Value = 0;
                            }));
                            return;
                        }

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
                            string chunk = bitString.Substring(i, Math.Min(8, bitString.Length - i)).PadRight(8, '0');
                        encoded.Add(Convert.ToByte(chunk, 2));
                        UpdateProgress(i, bitString.Length, 50, 50);
                    }

                    using (BinaryWriter writer = new BinaryWriter(File.Create(outputFile)))
                    {
                        writer.Write(Path.GetFileName(inputFile).Length);
                        writer.Write(Path.GetFileName(inputFile).ToCharArray());

                        writer.Write(archivePassword.Length);
                        writer.Write(archivePassword.ToCharArray());

                        writer.Write(freq.Count);
                        foreach (var kv in freq)
                        {
                            if (cancelRequested)
                            {
                                Invoke((Action)(() =>
                                {
                                    MessageBox.Show("The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                    progressBarFile.Value = 0;
                                }));
                                return;
                            }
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
                            writer.Write(kv.Key);
                            writer.Write(kv.Value);
                        }

                        writer.Write(bitLen);
                        writer.Write(encoded.ToArray());
                    }

                    if (cancelRequested)
                    {
                        Invoke((Action)(() =>
                        {
                            MessageBox.Show("The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            progressBarFile.Value = 0;
                        }));
                        return;
                    }

                    long compressedSize = new FileInfo(outputFile).Length;
                    double ratio = (1 - (double)compressedSize / originalSize) * 100;

                    Invoke((Action)(() =>
                    {
                        progressBarFile.Value = 0;
                        MessageBox.Show("File compressed successfully ", "Done");

                    }));

                    Invoke((Action)(() =>
                    {
                        if (!cancelRequested)
                        {
                            MessageBox.Show($"Compression completed: \n{outputFile}\n " +
                                            $" The Orginal Size: {originalSize} Byte\n" +
                                            $" The Size After Compression: {compressedSize} Byte\n" +
                                            $" The Compression Ratio: {ratio:F2}% ");
                            progressBarFile.Value = 100;
                        }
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
                        pauseEvent.Set(); 
                        btnPause.Text = "Pause";
                        isPaused = false;
                        progressBarFile.Value = 0;
                    }));
                }
            });
        }


        private void btnDeCompressOneFile_Click(object sender, EventArgs e)
        {
            cancelRequested = false;
            progressBarFile.Value = 0;

            OpenFileDialog ofd = new OpenFileDialog();
            if (ofd.ShowDialog() != DialogResult.OK) return;


            string inputFile = ofd.FileName;

            MessageBox.Show("Decompressing ...", "Decompress File", MessageBoxButtons.OK, MessageBoxIcon.Information);

          
            isPaused = false;
            pauseEvent.Set();


            Task.Run(() =>
            {
                try
                {
                    byte[] data = File.ReadAllBytes(inputFile);
                    using (BinaryReader reader = new BinaryReader(new MemoryStream(data)))
                    {
                        int nameLen = reader.ReadInt32();
                        string fileName = new string(reader.ReadChars(nameLen));
                        string outputFile = Path.Combine(Path.GetDirectoryName(inputFile), fileName);

                        int passLen = reader.ReadInt32();
                        string storedPassword = new string(reader.ReadChars(passLen));

                        string inputPassword = Prompt.ShowDialog(" Confirming Your Password :", "Confirm");
                        if (string.IsNullOrWhiteSpace(inputPassword) || inputPassword != storedPassword)
                        {
                            Invoke((Action)(() =>
                            {
                                MessageBox.Show("Please Enter a correct Password!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                progressBarFile.Value = 0;
                            }));
                            return;
                        }

                        int symbolCount = reader.ReadInt32();
                        var freq = new Dictionary<byte, int>();
                        for (int i = 0; i < symbolCount; i++)
                        {
                             pauseEvent.Wait();
                            //if (cancelRequested) return;
                            if (cancelRequested)
                            {
                                Invoke((Action)(() =>
                                {
                                    MessageBox.Show("The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                    progressBarFile.Value = 0;
                                }));
                                return;
                            }
                            byte sym = reader.ReadByte();
                            int count = reader.ReadInt32();
                            freq[sym] = count;
                        }

                        var sorted = freq.OrderByDescending(kv => kv.Value).Select(kv => new SymbolFreq { Symbol = kv.Key, Frequency = kv.Value }).ToList();
                        var codeTable = new Dictionary<byte, string>();
                        BuildShannonFanoCode(sorted, codeTable, "");
                        var reverseTable = codeTable.ToDictionary(kv => kv.Value, kv => kv.Key);

                        int bitLen = reader.ReadInt32();
                        int byteLen = (bitLen + 7) / 8;
                        byte[] encoded = reader.ReadBytes(byteLen);

                        StringBuilder bits = new StringBuilder();
                        foreach (byte b in encoded)
                        {
                             pauseEvent.Wait();
                            //if (cancelRequested) return;
                            if (cancelRequested)
                            {
                                Invoke((Action)(() =>
                                {
                                    MessageBox.Show("The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                    progressBarFile.Value = 0;
                                }));
                                return;
                            }

                            bits.Append(Convert.ToString(b, 2).PadLeft(8, '0'));
                        }

                        string bitString = bits.ToString().Substring(0, bitLen);
                        List<byte> output = new List<byte>();
                        StringBuilder buffer = new StringBuilder();

                        foreach (char c in bitString)
                        {
                            pauseEvent.Wait();
                           // if (cancelRequested) return;
                          if (cancelRequested)
                            {
                                Invoke((Action)(() =>
                                {
                                    MessageBox.Show("The operation was cancelled !", "Cancel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                    progressBarFile.Value = 0;
                                }));
                                return;
                            }

                            buffer.Append(c);
                            if (reverseTable.TryGetValue(buffer.ToString(), out byte val))
                            {
                                output.Add(val);
                                buffer.Clear();
                            }
                        }

                        File.WriteAllBytes(outputFile, output.ToArray());
                        Invoke((Action)(() =>
                        {
                            progressBarFile.Value = 100;
                            MessageBox.Show(" Decompression succeeded to :\n" + outputFile, "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            progressBarFile.Value = 0;
                        }));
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
            pauseEvent.Set(); // Force unblock any paused operation
            btnCancel.Enabled = false;
            btnPause.Enabled = false;
            progressBarFile.Value = 0;
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
       
            cancelRequested = true; 
            pauseEvent.Set();
    
            btnCancel.Enabled = false;
            btnPause.Enabled = false;
   
            progressBarFile.Value = 0;

            this.Close();
            Form2 f2 = new Form2();
            f2.Show();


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

        private void progressBarFile_Click(object sender, EventArgs e)
        {

        }

        private void Form8_Load(object sender, EventArgs e)
        {

        }
    }
}
