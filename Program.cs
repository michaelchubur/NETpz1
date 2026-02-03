using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace MatrixMinVector
{
    public abstract class MatrixProcessor
    {
        protected int[,] Matrix;
        protected int Rows;
        protected int Cols;

        public MatrixProcessor(int rows, int cols)
        {
            Rows = rows;
            Cols = cols;
            Matrix = new int[rows, cols];
            Randomize();
        }

        private void Randomize()
        {
            Random rand = new Random();
            for (int i = 0; i < Rows; i++)
                for (int j = 0; j < Cols; j++)
                    Matrix[i, j] = rand.Next(1, 10000);
        }

        public abstract int[] GetMinVector();
    }

    public class MPSequential : MatrixProcessor
    {
        public MPSequential(int rows, int cols) : base(rows, cols) { }

        public override int[] GetMinVector()
        {
            int[] result = new int[Cols];
            for (int j = 0; j < Cols; j++)
            {
                int min = Matrix[0, j];
                for (int i = 1; i < Rows; i++)
                {
                    if (Matrix[i, j] < min) min = Matrix[i, j];
                }
                result[j] = min;
            }
            return result;
        }
    }

    public class MPParallel : MatrixProcessor
    {
        private int _maxDegree;
        public MPParallel(int rows, int cols, int threadCount) : base(rows, cols)
        {
            _maxDegree = threadCount;
        }

        public override int[] GetMinVector()
        {
            int[] result = new int[Cols];

            var options = new ParallelOptions { MaxDegreeOfParallelism = _maxDegree };

            Parallel.ForEach(Enumerable.Range(0, Cols), options, j =>
            {
                int min = Matrix[0, j];
                for (int i = 1; i < Rows; i++)
                {
                    if (Matrix[i, j] < min) min = Matrix[i, j];
                }
                result[j] = min;
            });

            return result;
        }
    }

    class Program
    {
        static void Main()
        {
            int[] sizes = { 2000, 4000, 8000 };
            int[] threadVariants = { 2, 4, 8 };

            Console.WriteLine(String.Format("{0,-15} | {1,-8} | {2,-10} | {3,-10} | {4,-8}",
                "Matrix Size", "Threads", "Seq(ms)", "Par(ms)", "Speedup"));
            Console.WriteLine(new string('-', 60));

            foreach (int size in sizes)
            {
                MatrixProcessor seqProc = new MPSequential(size, size);

                Stopwatch sw = Stopwatch.StartNew();
                seqProc.GetMinVector();
                sw.Stop();
                long timeSeq = sw.ElapsedMilliseconds;

                foreach (int threads in threadVariants)
                {
                    MatrixProcessor parProc = new MPParallel(size, size, threads);

                    sw.Restart();
                    parProc.GetMinVector();
                    sw.Stop();
                    long timePar = sw.ElapsedMilliseconds;

                    double speedup = (double)timeSeq / (timePar == 0 ? 1 : timePar);

                    Console.WriteLine(String.Format("{0,-15} | {1,-8} | {2,-10} | {3,-10} | {4,-8:F2}",
                        $"{size}x{size}", threads, timeSeq, timePar, speedup));
                }
                Console.WriteLine(new string('-', 60));
            }

            Console.WriteLine("\nTesting Complete. Press any key to exit.");
            Console.ReadKey();
        }
    }
}