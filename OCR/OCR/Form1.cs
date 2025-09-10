using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace OCR
{
    public partial class Form1 : Form
    {
        private readonly HttpClient _httpClient;
        private readonly string _baseUrl;
        private readonly string baseUrl = "http://127.0.0.1:5000";
        string connectionString = @"Server=localhost;Database=OCRDB;User Id=OCR;Password=1234;TrustServerCertificate=True;";



        public Form1()
        {
            InitializeComponent();
            _baseUrl = baseUrl.TrimEnd('/');
            _httpClient = new HttpClient();
            CargarDatosDesdeDB();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                Console.WriteLine("Conectado correctamente a SQL Server.");
            }
        }

        private void CargarDatosDesdeDB()
        {

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = "SELECT Id, DocName, OcrText, DocSize FROM OCRDocuments";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    dataGridView1.Rows.Clear();

                    while (reader.Read())
                    {
                        string id = reader["Id"].ToString();
                        string docName = reader["DocName"].ToString();
                        string ocrText = reader["OcrText"].ToString();
                        string docSize = reader["DocSize"].ToString();

                        dataGridView1.Rows.Add(id, docName, ocrText, docSize);
                    }
                }
            }
        }

        public async Task<string> ExtractTextAsync(string imagePath, string lang = "eng")
        {
            try
            {
                using var form = new MultipartFormDataContent();
                using var fileStream = System.IO.File.OpenRead(imagePath);
                var fileContent = new StreamContent(fileStream);
                fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/octet-stream");
                form.Add(fileContent, "image", Path.GetFileName(imagePath));
                form.Add(new StringContent(lang), "lang");

                var response = await _httpClient.PostAsync($"{_baseUrl}/ocr", form);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                Console.WriteLine("JSON recibido de Flask: " + json); 
                return json;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al conectar con el servidor OCR:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Filter = "Imágenes|*.jpg;*.jpeg;*.png;*.bmp";
                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    string selectedFile = openFileDialog.FileName;
                    _ = ProcessImage(selectedFile); 
                }
            } 
        }


        private async Task ProcessImage(string imagePath, string lang = "eng")
        {
            try
            {
                string json = await ExtractTextAsync(imagePath, lang);

                if (string.IsNullOrEmpty(json))
                {
                    MessageBox.Show("No se recibió respuesta del servidor OCR.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string ocrText = "";

                try
                {
                    using var doc = JsonDocument.Parse(json);

                    if (doc.RootElement.TryGetProperty("text", out JsonElement textElement))
                    {
                        ocrText = textElement.GetString();
                        if (string.IsNullOrWhiteSpace(ocrText))
                        {
                            ocrText = "(No se detectó texto en la imagen)";
                        }
                    }
                    else if (doc.RootElement.TryGetProperty("error", out JsonElement errorElement))
                    {
                        ocrText = "(Error del OCR: " + errorElement.GetString() + ")";
                    }
                    else
                    {
                        ocrText = "(Respuesta inesperada del servidor)";
                    }
                }
                catch
                {
                    ocrText = "(No se pudo parsear la respuesta del servidor)";
                }

                string fileName = Path.GetFileName(imagePath);
                long fileSize = new FileInfo(imagePath).Length;

                dataGridView1.Invoke((MethodInvoker)delegate
                {
                    dataGridView1.Rows.Add(Guid.NewGuid().ToString(), fileName, ocrText, $"{fileSize / 1024} KB");
                });

                MessageBox.Show("Archivo procesado correctamente.\n\nOCR:\n" + ocrText, "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al procesar el archivo:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void GuardarEnDB()
        {
            if (dataGridView1.Rows.Count == 0)
            {
                MessageBox.Show("No hay datos para guardar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string connectionString = @"Server=localhost;Database=OCRDB;User Id=OCR;Password=1234;TrustServerCertificate=True;";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                foreach (DataGridViewRow row in dataGridView1.Rows)
                {
                    if (row.IsNewRow) continue;

                    string id = Guid.NewGuid().ToString();
                    string docName = row.Cells["doc_name"].Value?.ToString();
                    string ocrText = row.Cells["ocr_text"].Value?.ToString();
                    string docSize = row.Cells["doc_size"].Value?.ToString();

                    string query = "INSERT INTO OCRDocuments (Id, DocName, OcrText, DocSize) VALUES (@Id, @DocName, @OcrText, @DocSize)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.Parameters.AddWithValue("@DocName", docName);
                        cmd.Parameters.AddWithValue("@OcrText", ocrText);
                        cmd.Parameters.AddWithValue("@DocSize", docSize);

                        cmd.ExecuteNonQuery();
                    }
                }
            }

            MessageBox.Show("Datos guardados correctamente en la base de datos.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }


        private void btnGuardarDB_Click(object sender, EventArgs e)
        {
            GuardarEnDB();
        }

       
    }
}
