#nullable disable
#pragma warning disable CS8618 
#pragma warning disable CS8622 
#pragma warning disable CS0618 

using System;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Storage;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Devices;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using SensorIA.IA;

namespace SensorIA; // Tu nuevo y limpio namespace

public partial class MainPage : ContentPage
{
    private SKBitmap bitmapCirculo;
    private SKBitmap bitmapSubido;
    private bool mostrandoCirculo = true;
    private IDispatcherTimer timerEntrenamiento;
    private Stopwatch cronometro;

    
    private readonly string[] nombresColores = {
        "Rojo", "Verde", "Azul", "Amarillo", "Cian", "Magenta",
        "Naranja", "Morado", "Rosa", "Blanco", "Negro", "Gris"
    };
    
    private readonly string rutaPml;
    private readonly string rutaPpm;
    public MainPage()
    {
        // 1. Forzamos la cultura de los decimales
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = System.Globalization.CultureInfo.InvariantCulture;

        // 2. ASIGNAMOS LAS RUTAS AQUÍ ADENTRO
        rutaPml = Path.Combine(FileSystem.AppDataDirectory, "cerebro.pml");
        rutaPpm = Path.Combine(FileSystem.AppDataDirectory, "cerebro.ppm");

        // 3. Inicializamos los componentes
        InitializeComponent();

        timerEntrenamiento = Application.Current.Dispatcher.CreateTimer();
        timerEntrenamiento.Interval = TimeSpan.FromMilliseconds(100);
        timerEntrenamiento.Tick += (s, e) =>
        {
            if (cronometro != null && cronometro.IsRunning)
                btnEntrenar.Text = $"⏳ Entrenando... {cronometro.Elapsed.TotalSeconds:F1}s";
        };

        GenerarDatasetColoresInteligente();
        bitmapCirculo = GenerarRuedaCromatica(800);
    }

    private void Log(string mensaje)
    {
        MainThread.BeginInvokeOnMainThread(() => { lblConsola.Text += $"> {mensaje}\n"; });
    }

    private async void BtnCopiarLog_Clicked(object sender, EventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(lblConsola.Text))
        {
            await Clipboard.Default.SetTextAsync(lblConsola.Text);
            await DisplayAlert("Éxito", "Log copiado.", "OK");
        }
    }

    private void SwVista_Toggled(object sender, ToggledEventArgs e)
    {
        mostrandoCirculo = e.Value;
        canvasView.InvalidateSurface();
    }

    private async void BtnCargarImagen_Clicked(object sender, EventArgs e)
    {
        try
        {
            var resultado = await MediaPicker.Default.PickPhotoAsync();
            if (resultado != null)
            {
                using var stream = await resultado.OpenReadAsync();
                bitmapSubido = SKBitmap.Decode(stream);
                mostrandoCirculo = false;
                if (swVista.IsToggled) swVista.IsToggled = false;
                canvasView.InvalidateSurface();
                Log("Imagen cargada. Toca para analizar.");
            }
        }
        catch (Exception ex) { Log($"Error: {ex.Message}"); }
    }

    private async void BtnEntrenar_Clicked(object sender, EventArgs e)
    {
        try
        {
            btnEntrenar.IsEnabled = false;
            btnEntrenar.BackgroundColor = Color.FromArgb("#505050");
            Log("Entrenando red neuronal...");

            cronometro = Stopwatch.StartNew();
            timerEntrenamiento.Start();

            PerceptronMultiCapa rna = null;

            await Task.Run(() =>
            {
                // Blindaje regional para el hilo secundario (Crucial para que la librería entienda los decimales)
                System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
                System.Threading.Thread.CurrentThread.CurrentUICulture = System.Globalization.CultureInfo.InvariantCulture;

                // Llamada clásica y funcional a la IA
                rna = new PerceptronMultiCapa(rutaPml);
                rna.entrenar();
            });

            cronometro.Stop();
            timerEntrenamiento.Stop();

            btnEntrenar.Text = "1. Entrenar Cerebro";
            btnEntrenar.BackgroundColor = Color.FromArgb("#0078D7");
            btnEntrenar.IsEnabled = true;

            string mensajeExito = $"¡Entrenamiento exitoso!\nTiempo: {cronometro.Elapsed.TotalSeconds:F2}s\nError: {rna.E:F4}";
            Log(mensajeExito.Replace("\n", " | "));

            try { Vibration.Default.Vibrate(TimeSpan.FromSeconds(0.5)); } catch { }
            await DisplayAlert("IA Lista", mensajeExito, "OK");
        }
        catch (Exception ex)
        {
            cronometro?.Stop();
            timerEntrenamiento?.Stop();
            btnEntrenar.IsEnabled = true;
            btnEntrenar.BackgroundColor = Color.FromArgb("#0078D7");
            btnEntrenar.Text = "1. Entrenar Cerebro";
            Log($"ERROR de entrenamiento: {ex.Message}");
        }
    }

    private void OnCanvasViewPaintSurface(object sender, SKPaintSurfaceEventArgs e)
    {
        SKImageInfo info = e.Info;
        SKCanvas canvas = e.Surface.Canvas;
        canvas.Clear(SKColors.Transparent);

        SKBitmap bitmapActivo = mostrandoCirculo ? bitmapCirculo : bitmapSubido;
        if (bitmapActivo == null) return;

        float scale = Math.Min((float)info.Width / bitmapActivo.Width, (float)info.Height / bitmapActivo.Height);
        float x = (info.Width - scale * bitmapActivo.Width) / 2;
        float y = (info.Height - scale * bitmapActivo.Height) / 2;
        canvas.DrawBitmap(bitmapActivo, new SKRect(x, y, x + scale * bitmapActivo.Width, y + scale * bitmapActivo.Height));
    }

    private void OnCanvasViewTouch(object sender, SKTouchEventArgs e)
    {
        if (e.ActionType == SKTouchAction.Pressed)
        {
            if (!File.Exists(rutaPpm))
            {
                MainThread.BeginInvokeOnMainThread(() => DisplayAlert("Aviso", "Primero debes entrenar la red.", "OK"));
                return;
            }

            SKBitmap bitmapActivo = mostrandoCirculo ? bitmapCirculo : bitmapSubido;
            if (bitmapActivo == null) return;

            var info = canvasView.CanvasSize;
            float scale = Math.Min((float)info.Width / bitmapActivo.Width, (float)info.Height / bitmapActivo.Height);
            float xOffset = (info.Width - scale * bitmapActivo.Width) / 2;
            float yOffset = (info.Height - scale * bitmapActivo.Height) / 2;

            int pixelX = (int)((e.Location.X - xOffset) / scale);
            int pixelY = (int)((e.Location.Y - yOffset) / scale);

            if (pixelX >= 0 && pixelX < bitmapActivo.Width && pixelY >= 0 && pixelY < bitmapActivo.Height)
            {
                SKColor colorTocado = bitmapActivo.GetPixel(pixelX, pixelY);
                if (colorTocado.Alpha == 0) return;

                frmColorMuestra.BackgroundColor = Color.FromRgb(colorTocado.Red, colorTocado.Green, colorTocado.Blue);
                Log($"\n--- Análisis: RGB ({colorTocado.Red}, {colorTocado.Green}, {colorTocado.Blue})");

                PerceptronMultiCapa rna = new PerceptronMultiCapa(rutaPpm);
                rna.reconocer(new double[] { colorTocado.Red / 255.0, colorTocado.Green / 255.0, colorTocado.Blue / 255.0 });

                double maxValor = -999;
                int indiceGanador = -1;
                for (int i = 0; i < 12; i++)
                {
                    double valorActual = (rna.y.GetLength(0) == 1) ? rna.y[0, i] : rna.y[i, 0];
                    if (valorActual > maxValor) { maxValor = valorActual; indiceGanador = i; }
                }

                Log($"🧠 Predicción IA: ¡Es {nombresColores[indiceGanador].ToUpper()}!");
            }
            e.Handled = true;
        }
    }

    private SKBitmap GenerarRuedaCromatica(int size)
    {
        SKBitmap bmp = new SKBitmap(size, size);
        int radio = size / 2;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                double dx = x - radio;
                double dy = y - radio;
                double distancia = Math.Sqrt(dx * dx + dy * dy);
                if (distancia <= radio)
                {
                    double angulo = Math.Atan2(dy, dx) * 180 / Math.PI;
                    if (angulo < 0) angulo += 360;
                    bmp.SetPixel(x, y, HsvASkColor(angulo, distancia / radio, 1.0));
                }
                else bmp.SetPixel(x, y, SKColors.Transparent);
            }
        }
        return bmp;
    }

    private SKColor HsvASkColor(double h, double s, double v)
    {
        int hi = Convert.ToInt32(Math.Floor(h / 60)) % 6;
        double f = h / 60 - Math.Floor(h / 60);
        byte vInt = (byte)(v * 255), p = (byte)(v * 255 * (1 - s)), q = (byte)(v * 255 * (1 - f * s)), t = (byte)(v * 255 * (1 - (1 - f) * s));
        return hi switch { 0 => new SKColor(vInt, t, p), 1 => new SKColor(q, vInt, p), 2 => new SKColor(p, vInt, t), 3 => new SKColor(p, q, vInt), 4 => new SKColor(t, p, vInt), _ => new SKColor(vInt, p, q) };
    }

    private void GenerarDatasetColoresInteligente()
    {
        // Siempre destruimos memoria previa para forzar una base de datos limpia
        if (File.Exists(rutaPml)) File.Delete(rutaPml);
        if (File.Exists(rutaPpm)) File.Delete(rutaPpm);

        System.Globalization.CultureInfo formatoPunto = System.Globalization.CultureInfo.InvariantCulture;
        List<string> entradas = new List<string>();
        List<string> salidas = new List<string>();

        void AgregarPatron(double inR, double inG, double inB, int claseObjetivo)
        {
            inR = Math.Clamp(inR, 0, 1); inG = Math.Clamp(inG, 0, 1); inB = Math.Clamp(inB, 0, 1);
            entradas.Add($"{inR.ToString("F3", formatoPunto)}\t{inG.ToString("F3", formatoPunto)}\t{inB.ToString("F3", formatoPunto)}");
            string outStr = ""; for (int s = 0; s < 12; s++) { outStr += (s == claseObjetivo) ? "1\t" : "0\t"; }
            salidas.Add(outStr.Trim());
        }

        double[,] coloresBase = { { 1, 0, 0 }, { 0, 1, 0 }, { 0, 0, 1 }, { 1, 1, 0 }, { 0, 1, 1 }, { 1, 0, 1 }, { 1, 0.5, 0 }, { 0.5, 0, 0.5 }, { 1, 0.75, 0.8 }, { 1, 1, 1 }, { 0, 0, 0 }, { 0.5, 0.5, 0.5 } };

        for (int c = 0; c < 9; c++)
        {
            AgregarPatron(coloresBase[c, 0], coloresBase[c, 1], coloresBase[c, 2], c);
            for (double i = 0.9; i >= 0.3; i -= 0.1) AgregarPatron(coloresBase[c, 0] * i, coloresBase[c, 1] * i, coloresBase[c, 2] * i, c);
            for (double m = 0.1; m <= 0.8; m += 0.1) AgregarPatron(coloresBase[c, 0] + (1 - coloresBase[c, 0]) * m, coloresBase[c, 1] + (1 - coloresBase[c, 1]) * m, coloresBase[c, 2] + (1 - coloresBase[c, 2]) * m, c);
        }

        // Colores manuales (Blanco y Negro que ya tenías)
        for (double v = 0.85; v <= 1.0; v += 0.03) AgregarPatron(v, v, v, 9);
        for (double v = 0.0; v <= 0.20; v += 0.04) { AgregarPatron(v, v, v, 10); AgregarPatron(v + 0.02, v, v + 0.01, 10); }

        // ¡ESTA ES LA LÍNEA MÁGICA QUE FALTABA PARA EL GRIS (Clase 11)!
        for (double v = 0.30; v <= 0.70; v += 0.05) AgregarPatron(v, v, v, 11);

        using (StreamWriter file = new StreamWriter(rutaPml))
        {
            file.WriteLine("3 3 20 12");
            file.WriteLine("0.1");
#if ANDROID || IOS
            file.WriteLine("3000"); 
            file.WriteLine("0.03");
#else
            file.WriteLine("10000");
            file.WriteLine("0.01");
#endif
            file.WriteLine(entradas.Count.ToString());
            file.WriteLine("");
            foreach (var e in entradas) file.WriteLine(e);
            file.WriteLine("");
            foreach (var s in salidas) file.WriteLine(s);
        }
    }
}