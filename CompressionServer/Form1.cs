using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Windows.Forms;

namespace CompressionServer
{
    public partial class Form1 : Form
    {
        TcpListener server;

        public Form1()
        {
            InitializeComponent();
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            try
            {
                server = new TcpListener(IPAddress.Any, 5000);
                server.Start();
                txtLog.AppendText("Server Started...\n");

                Thread t = new Thread(Listen);
                t.IsBackground = true;
                t.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void Listen()
        {
            while (true)
            {
                try
                {
                    TcpClient client = server.AcceptTcpClient();
                    txtLog.Invoke(new Action(() =>
                    {
                        txtLog.AppendText("Client Connected\n");
                    }));

                    Thread t = new Thread(() => HandleClient(client));
                    t.IsBackground = true;
                    t.Start();
                }
                catch
                {
                    break;
                }
            }
        }

        private void ReadExact(NetworkStream stream, byte[] buffer, int size)
        {
            int offset = 0;
            while (offset < size)
            {
                int read = stream.Read(buffer, offset, size - offset);
                if (read <= 0) throw new Exception("Connection closed");
                offset += read;
            }
        }

        private void HandleClient(TcpClient client)
        {
            try
            {
                NetworkStream stream = client.GetStream();

                // 1. READ FILE SIZE (4 bytes)
                byte[] sizeBuffer = new byte[4];
                ReadExact(stream, sizeBuffer, 4);
                int fileSize = BitConverter.ToInt32(sizeBuffer, 0);

                // 2. READ FILE DATA
                byte[] buffer = new byte[4096];
                MemoryStream ms = new MemoryStream();
                int total = 0;

                while (total < fileSize)
                {
                    int toRead = Math.Min(buffer.Length, fileSize - total);
                    int read = stream.Read(buffer, 0, toRead);
                    if (read <= 0) throw new Exception("Client disconnected");

                    ms.Write(buffer, 0, read);
                    total += read;
                }

                byte[] fileBytes = ms.ToArray();

                // 3. COMPRESS
                byte[] compressed;
                using (MemoryStream outStream = new MemoryStream())
                {
                    using (GZipStream gzip = new GZipStream(outStream, CompressionMode.Compress))
                    {
                        gzip.Write(fileBytes, 0, fileBytes.Length);
                    }
                    compressed = outStream.ToArray();
                }

                // 4. SEND COMPRESSED SIZE (4 bytes)
                byte[] compSize = BitConverter.GetBytes(compressed.Length);
                stream.Write(compSize, 0, compSize.Length);

                // 5. SEND COMPRESSED DATA
                stream.Write(compressed, 0, compressed.Length);

                txtLog.Invoke(new Action(() =>
                {
                    txtLog.AppendText("Compressed File Sent\n");
                }));

                client.Close();
            }
            catch (Exception ex)
            {
                txtLog.Invoke(new Action(() =>
                {
                    txtLog.AppendText("Error: " + ex.Message + "\n");
                }));
            }
        }
    }
}
