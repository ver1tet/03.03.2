using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WinFormsApp9
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }


        private async void btnStart_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    string folderPath = fbd.SelectedPath;


                    string[] files = Directory.GetFiles(folderPath, "*.txt", SearchOption.AllDirectories);
                    int fileCount = files.Length;

                    if (fileCount == 0)
                    {
                        MessageBox.Show("У цій папці немає .txt файлів.", "Інфо", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    btnStart.Enabled = false;
                    listBoxLog.Items.Clear();
                    lblStats.Text = "Статус: Шифрування запущено...";

                    Stopwatch stopwatch = Stopwatch.StartNew();
                    int completedFiles = 0;

                    var tcs = new TaskCompletionSource<bool>();

                    foreach (string file in files)
                    {
                        ThreadPool.QueueUserWorkItem(async (state) =>
                        {
                            string currentFile = (string)state;

                            Invoke(new Action(() => {
                                listBoxLog.Items.Add($"[ПОЧАТОК] {Path.GetFileName(currentFile)}");
                            }));

                            try
                            {
                                string text = File.ReadAllText(currentFile, Encoding.UTF8);
                                StringBuilder encrypted = new StringBuilder();
                                foreach (char c in text)
                                {
                                    encrypted.Append((char)(c + 3));
                                }

                                string outputPath = currentFile.Replace(".txt", "_encrypted.txt");

                                await File.WriteAllTextAsync(outputPath, encrypted.ToString(), Encoding.UTF8);
                            }
                            catch (Exception ex)
                            {
                                Invoke(new Action(() => {
                                    listBoxLog.Items.Add($"[ПОМИЛКА] {Path.GetFileName(currentFile)}: {ex.Message}");
                                }));
                            }
                            finally
                            {
                                int currentCount = Interlocked.Increment(ref completedFiles);
                                if (currentCount == fileCount)
                                {
                                    tcs.SetResult(true);
                                }
                            }
                        }, file);
                    }


                    await tcs.Task;
                    stopwatch.Stop();

                    lblStats.Text = $"Оброблено файлів: {completedFiles} | Час: {stopwatch.Elapsed.TotalSeconds:F2} сек.";
                    MessageBox.Show("Усі файли зашифровано через ThreadPool!", "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    btnStart.Enabled = true;
                }
            }
        }
    }
}