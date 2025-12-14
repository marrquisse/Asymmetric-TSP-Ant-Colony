using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace AntColonyWPF
{
    public partial class MainWindow : Window
    {
        private const int NumCities = 300;
        private const double CanvasSize = 600.0;

        public MainWindow()
        {
            InitializeComponent();
        }

        private async void RunAntColony_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInputs(out double alpha, out double beta, out double rho, out int numAnts, out int numIterations)) return;

            try
            {
                SetBusyState(true);
                txtResult.Text = "⏳ Генерація та розрахунок...";

                List<City> cities = GenerateRandomCities(NumCities, CanvasSize);

                var resultData = await Task.Run(() =>
                {
                    var aco = new AntColonyOptimization(cities, numIterations)
                    { Alpha = alpha, Beta = beta, Rho = rho, NumberOfAnts = numAnts };

                    DateTime start = DateTime.Now;
                    aco.Solve();
                    return new { Aco = aco, Duration = DateTime.Now - start, Cities = cities };
                });

                txtResult.Text = $"✅ Завершено!\nL = {resultData.Aco.BestTourLength:F2}\nЧас: {resultData.Duration.TotalSeconds:F2} с.";
                DrawTour(resultData.Aco.BestTour, resultData.Cities);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
            finally { SetBusyState(false); }
        }

        private async void RunAutoTest_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                SetBusyState(true);
                txtResult.Text = "🚀 Запуск АВТО-ТЕСТУ...\nБудуємо графіки...\n\n";

                List<Point> dataAlpha = new List<Point>();
                List<Point> dataBeta = new List<Point>();
                List<Point> dataRho = new List<Point>();

                List<City> testCities = GenerateRandomCities(NumCities, CanvasSize);

                int testAnts = 20;
                int testIters = 40;

                double[] alphaValues = { 0.1, 0.5, 1.0, 2.0, 3.0, 5.0 };
                txtResult.Text += "--- Тест Alpha ---\n";
                foreach (var a in alphaValues)
                {
                    double score = await RunSingleTest(testCities, a, 5.0, 0.5, testAnts, testIters);
                    dataAlpha.Add(new Point(a, score));
                    txtResult.Text += $"α={a}: {score:F0}\n";
                    txtResult.ScrollToEnd();
                }

                double[] betaValues = { 1.0, 3.0, 5.0, 7.0, 10.0 };
                txtResult.Text += "\n--- Тест Beta ---\n";
                foreach (var b in betaValues)
                {
                    double score = await RunSingleTest(testCities, 1.0, b, 0.5, testAnts, testIters);
                    dataBeta.Add(new Point(b, score));
                    txtResult.Text += $"β={b}: {score:F0}\n";
                    txtResult.ScrollToEnd();
                }

                double[] rhoValues = { 0.1, 0.3, 0.5, 0.7, 0.9 };
                txtResult.Text += "\n--- Тест Rho ---\n";
                foreach (var r in rhoValues)
                {
                    double score = await RunSingleTest(testCities, 1.0, 5.0, r, testAnts, testIters);
                    dataRho.Add(new Point(r, score));
                    txtResult.Text += $"ρ={r}: {score:F0}\n";
                    txtResult.ScrollToEnd();
                }

                txtResult.Text += "\n✅ Готово! Перейдіть на вкладку 'Графіки'.";

                TabGraphs.IsSelected = true;

                DrawChart(GraphCanvasAlpha, dataAlpha, "Alpha", "Довжина шляху");
                DrawChart(GraphCanvasBeta, dataBeta, "Beta", "Довжина шляху");
                DrawChart(GraphCanvasRho, dataRho, "Rho", "Довжина шляху");

            }
            catch (Exception ex) { MessageBox.Show($"Помилка: {ex.Message}"); }
            finally { SetBusyState(false); }
        }

        private void DrawChart(Canvas canvas, List<Point> data, string xLabel, string yLabel)
        {
            canvas.Children.Clear();
            if (data.Count < 2) return;

            double padding = 30;
            double width = canvas.ActualWidth > 0 ? canvas.ActualWidth : 500;
            double height = canvas.ActualHeight > 0 ? canvas.ActualHeight : 200;

            double graphW = width - 2 * padding;
            double graphH = height - 2 * padding;

            double minX = data.Min(p => p.X);
            double maxX = data.Max(p => p.X);
            double minY = data.Min(p => p.Y) * 0.9;
            double maxY = data.Max(p => p.Y) * 1.1;

            double GetX(double val) => padding + (val - minX) / (maxX - minX) * graphW;
            double GetY(double val) => height - padding - (val - minY) / (maxY - minY) * graphH;

            Line xAxis = new Line { X1 = padding, Y1 = height - padding, X2 = width - padding, Y2 = height - padding, Stroke = Brushes.Black, StrokeThickness = 1 };
            Line yAxis = new Line { X1 = padding, Y1 = height - padding, X2 = padding, Y2 = padding, Stroke = Brushes.Black, StrokeThickness = 1 };
            canvas.Children.Add(xAxis);
            canvas.Children.Add(yAxis);

            for (int i = 0; i <= 5; i++)
            {
                double valY = minY + (maxY - minY) * i / 5.0;
                double yPos = GetY(valY);

                Line gridLine = new Line { X1 = padding, Y1 = yPos, X2 = width - padding, Y2 = yPos, Stroke = Brushes.LightGray, StrokeThickness = 0.5 };
                canvas.Children.Add(gridLine);

                TextBlock textY = new TextBlock { Text = valY.ToString("F0"), FontSize = 10 };
                Canvas.SetLeft(textY, 0);
                Canvas.SetTop(textY, yPos - 7);
                canvas.Children.Add(textY);
            }

            Polyline line = new Polyline { Stroke = Brushes.Blue, StrokeThickness = 2 };
            foreach (var p in data)
            {
                line.Points.Add(new Point(GetX(p.X), GetY(p.Y)));
            }
            canvas.Children.Add(line);

            foreach (var p in data)
            {
                double px = GetX(p.X);
                double py = GetY(p.Y);

                Ellipse dot = new Ellipse { Width = 6, Height = 6, Fill = Brushes.Red };
                Canvas.SetLeft(dot, px - 3);
                Canvas.SetTop(dot, py - 3);
                canvas.Children.Add(dot);

                TextBlock textX = new TextBlock { Text = p.X.ToString("0.0"), FontSize = 10 };
                Canvas.SetLeft(textX, px - 10);
                Canvas.SetTop(textX, height - padding + 2);
                canvas.Children.Add(textX);
            }
        }

        private async Task<double> RunSingleTest(List<City> cities, double a, double b, double r, int ants, int iters)
        {
            return await Task.Run(() => {
                var aco = new AntColonyOptimization(cities, iters) { Alpha = a, Beta = b, Rho = r, NumberOfAnts = ants };
                aco.Solve();
                return aco.BestTourLength;
            });
        }

        private bool ValidateInputs(out double alpha, out double beta, out double rho, out int ants, out int iters)
        {
            alpha = beta = rho = 0; ants = iters = 0;
            var c = CultureInfo.InvariantCulture;
            if (!double.TryParse(txtAlpha.Text, NumberStyles.Any, c, out alpha) || alpha < 0) { MessageBox.Show("Помилка Alpha"); return false; }
            if (!double.TryParse(txtBeta.Text, NumberStyles.Any, c, out beta) || beta < 0) { MessageBox.Show("Помилка Beta"); return false; }
            if (!double.TryParse(txtRho.Text, NumberStyles.Any, c, out rho) || rho <= 0 || rho >= 1) { MessageBox.Show("Помилка Rho"); return false; }
            if (!int.TryParse(txtNumAnts.Text, out ants) || ants <= 0) { MessageBox.Show("Помилка Ant Count"); return false; }
            if (!int.TryParse(txtNumIterations.Text, out iters) || iters <= 0) { MessageBox.Show("Помилка Iterations"); return false; }
            return true;
        }

        private void SetBusyState(bool isBusy) { BtnRun.IsEnabled = !isBusy; BtnAutoTest.IsEnabled = !isBusy; ProgressBarACO.IsIndeterminate = isBusy; }

        private List<City> GenerateRandomCities(int count, double scale)
        {
            var r = new Random();
            var list = new List<City>();
            for (int i = 0; i < count; i++) list.Add(new City(i, 10 + r.NextDouble() * (scale - 20), 10 + r.NextDouble() * (scale - 20)));
            return list;
        }

        private void DrawTour(List<int> tour, List<City> cities)
        {
            VisualizationCanvas.Children.Clear();
            if (tour == null || tour.Count < 2) return;
            Polyline line = new Polyline { Stroke = Brushes.Firebrick, StrokeThickness = 1.5 };
            foreach (int id in tour) line.Points.Add(new Point(cities[id].X, cities[id].Y));
            VisualizationCanvas.Children.Add(line);

            foreach (var c in cities)
            {
                Ellipse el = new Ellipse { Width = 3, Height = 3, Fill = Brushes.RoyalBlue };
                Canvas.SetLeft(el, c.X - 1.5); Canvas.SetTop(el, c.Y - 1.5);
                VisualizationCanvas.Children.Add(el);
            }
        }
    }
}