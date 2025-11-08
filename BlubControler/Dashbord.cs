using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BlubControler
{
    public partial class Dashbord : Form
    {
        // --- ESP32 Configuration ---
        private const string esp32Hostname = "espbulbtacontroller.local"; // mDNS hostname
        private const string esp32APIP = "192.168.4.1";                   // fallback AP mode IP

        private static readonly HttpClient client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(5)
        };

        private bool isLedOn = true;                // Track LED state
        private string activeBaseUrl = $"http://{esp32Hostname}"; // Current reachable base URL

        public Dashbord()
        {
            InitializeComponent();
        }
        private async void Dashbord_Load(object sender, EventArgs e)
        {
            await DetectEsp32ConnectionAsync();
        }
        private async Task DetectEsp32ConnectionAsync()
        {
            try
            {
                var resp = await client.GetAsync($"http://{esp32Hostname}/status");
                resp.EnsureSuccessStatusCode();
                string msg = await resp.Content.ReadAsStringAsync();

                if (msg.StartsWith("STATUS:CONNECTED"))
                {
                    activeBaseUrl = $"http://{esp32Hostname}";
                    MessageBox.Show("✅ ESP32 connected via Wi-Fi!", "Connected",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }
            catch { /* ignore */ }
            try
            {
                var resp = await client.GetAsync($"http://{esp32APIP}/status");
                resp.EnsureSuccessStatusCode();
                string msg = await resp.Content.ReadAsStringAsync();

                if (msg.StartsWith("STATUS:AP_MODE"))
                {
                    activeBaseUrl = $"http://{esp32APIP}";
                    MessageBox.Show(
                        "ESP32 is in configuration mode.\n\n" +
                        "Please connect your PC to the Wi-Fi network:\n" +
                        "  SSID: ESP_CONFIG_TA\n  Password: 12345678\n\n" +
                        "Then configure Wi-Fi via your browser at 192.168.4.1.",
                        "AP Mode Detected",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }
            }
            catch { /* ignore */ }
            MessageBox.Show(
                "❌ ESP32 not reachable.\n\n" +
                "Ensure it’s powered on and connected to Wi-Fi or in AP mode.",
                "Connection Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
        private async Task<bool> SendCommandAsync(string command)
        {
            try
            {
                string url = $"{activeBaseUrl}/{command}";
                var response = await client.GetAsync(url);
                response.EnsureSuccessStatusCode();

                string result = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"ESP32 replied: {result}");
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"⚠️ Failed to send command.\n\n{ex.Message}",
                    "Communication Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                await DetectEsp32ConnectionAsync(); // Re-check connection if failed
                return false;
            }
        }
        
        private async void btn_on_off_Click(object sender, EventArgs e)
        {
            string command = isLedOn ? "on" : "off";
            bool ok = await SendCommandAsync(command);
            if (!ok) return;

            isLedOn = !isLedOn;

            pic_blub_on.Visible = isLedOn;
            pic_blub_off.Visible = !isLedOn;
        }
    }
}
