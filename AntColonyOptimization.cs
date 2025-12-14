using System;
using System.Collections.Generic;
using System.Linq;

namespace AntColonyWPF
{
    public class City
    {
        public int Id { get; set; }
        public double X { get; set; }
        public double Y { get; set; }

        public City(int id, double x, double y)
        {
            Id = id;
            X = x;
            Y = y;
        }
    }

    public class AntColonyOptimization
    {
        public double Alpha { get; set; }
        public double Beta { get; set; }
        public double Rho { get; set; }
        public int NumberOfAnts { get; set; }
        public int NumberOfIterations { get; set; }

        public double InitialPheromone { get; set; } = 0.1;
        public double PheromoneDepositFactor { get; set; } = 100.0;

        private readonly List<City> cities;
        private readonly Random random;
        private double[,] distanceMatrix;
        private double[,] pheromoneMatrix;

        public List<int> BestTour { get; private set; } = new List<int>();
        public double BestTourLength { get; private set; } = double.MaxValue;

        public AntColonyOptimization(List<City> cities, int numberOfIterations)
        {
            this.cities = cities ?? throw new ArgumentNullException(nameof(cities));
            this.NumberOfIterations = numberOfIterations;
            this.random = new Random();

            InitializeDistanceMatrix();
            InitializePheromoneMatrix();
        }

        private void InitializeDistanceMatrix()
        {
            int n = cities.Count;
            distanceMatrix = new double[n, n];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    if (i == j)
                    {
                        distanceMatrix[i, j] = double.MaxValue;
                    }
                    else
                    {
                        double dx = cities[i].X - cities[j].X;
                        double dy = cities[i].Y - cities[j].Y;
                        double dist = Math.Sqrt(dx * dx + dy * dy);


                        double baseDistance = Math.Max(dist, 5.0);


                        if (i < j)
                        {
                            double asymmetryFactor = random.NextDouble() * 20.0;

                            distanceMatrix[i, j] = Math.Min(baseDistance + asymmetryFactor, 150.0);
                            distanceMatrix[j, i] = Math.Min(baseDistance - asymmetryFactor + 20.0, 150.0);
                        }
                    }
                }
            }
        }

        private void InitializePheromoneMatrix()
        {
            int n = cities.Count;
            pheromoneMatrix = new double[n, n];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    pheromoneMatrix[i, j] = InitialPheromone;
                }
            }
        }

        public void Solve()
        {
            for (int iteration = 0; iteration < NumberOfIterations; iteration++)
            {
                List<List<int>> antTours = new List<List<int>>();
                List<double> antTourLengths = new List<double>();

                for (int k = 0; k < NumberOfAnts; k++)
                {
                    var tour = ConstructAntTour(random.Next(cities.Count));
                    var length = CalculateTourLength(tour);

                    antTours.Add(tour);
                    antTourLengths.Add(length);

                    if (length < BestTourLength)
                    {
                        BestTourLength = length;
                        BestTour = new List<int>(tour);
                    }
                }

                UpdatePheromone(antTours, antTourLengths);
            }
        }

        private List<int> ConstructAntTour(int startCityIndex)
        {
            int n = cities.Count;
            List<int> tour = new List<int> { startCityIndex };
            HashSet<int> visited = new HashSet<int> { startCityIndex };
            int currentCity = startCityIndex;

            while (tour.Count < n)
            {
                int nextCity = SelectNextCity(currentCity, visited);
                if (nextCity == -1) break;

                tour.Add(nextCity);
                visited.Add(nextCity);
                currentCity = nextCity;
            }

            if (tour.Count == n)
            {
                tour.Add(startCityIndex);
            }

            return tour;
        }

        private int SelectNextCity(int currentCity, HashSet<int> visited)
        {
            int n = cities.Count;

            List<int> unvisited = new List<int>();
            for (int i = 0; i < n; i++)
                if (!visited.Contains(i)) unvisited.Add(i);

            if (unvisited.Count == 0) return -1;


            double[] probs = new double[unvisited.Count];
            double sumProbs = 0.0;

            for (int i = 0; i < unvisited.Count; i++)
            {
                int targetCity = unvisited[i];
                double pheromone = pheromoneMatrix[currentCity, targetCity];
                double dist = distanceMatrix[currentCity, targetCity];

                double heuristic = 1.0 / dist;

                double p = Math.Pow(pheromone, Alpha) * Math.Pow(heuristic, Beta);
                probs[i] = p;
                sumProbs += p;
            }

            double randomPoint = random.NextDouble() * sumProbs;
            double currentSum = 0.0;

            for (int i = 0; i < unvisited.Count; i++)
            {
                currentSum += probs[i];
                if (currentSum >= randomPoint)
                    return unvisited[i];
            }
            return unvisited.Last();
        }

        private void UpdatePheromone(List<List<int>> antTours, List<double> antTourLengths)
        {
            int n = cities.Count;

            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    pheromoneMatrix[i, j] *= (1.0 - Rho);

                    if (pheromoneMatrix[i, j] < 0.0001) pheromoneMatrix[i, j] = 0.0001;
                }
            }

            for (int k = 0; k < antTours.Count; k++)
            {
                var tour = antTours[k];
                var length = antTourLengths[k];

                if (tour.Count < n + 1 || length <= 0) continue;

                double deposit = PheromoneDepositFactor / length;

                for (int i = 0; i < tour.Count - 1; i++)
                {
                    int from = tour[i];
                    int to = tour[i + 1];

                    pheromoneMatrix[from, to] += deposit;
                }
            }
        }

        public double CalculateTourLength(List<int> tour)
        {
            double length = 0;
            if (tour == null || tour.Count < 2) return 0;

            for (int i = 0; i < tour.Count - 1; i++)
            {
                length += distanceMatrix[tour[i], tour[i + 1]];
            }
            return length;
        }
    }
}