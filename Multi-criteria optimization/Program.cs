using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MultiObjectiveOptimization
{
    class Program
    {
        static List<string> currentProtocol = new List<string>();

        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("===================================================================");
            Console.WriteLine(" БАГАТОКРИТЕРІАЛЬНА ОПТИМІЗАЦІЯ (ТЕОРЕТИКО-ІГРОВИЙ ПІДХІД)");
            Console.WriteLine("===================================================================\n");

            Console.Write("Введіть кількість змінних (n): ");
            if (!int.TryParse(Console.ReadLine(), out int n) || n <= 0) return;

            Console.Write("Введіть кількість обмежень (m): ");
            if (!int.TryParse(Console.ReadLine(), out int m) || m <= 0) return;

            Console.Write("Введіть кількість цільових функцій (k): ");
            if (!int.TryParse(Console.ReadLine(), out int k) || k <= 0) return;

            List<double[]> objectives = new List<double[]>();
            List<bool> isMaxList = new List<bool>();

            for (int i = 0; i < k; i++)
            {
                Console.WriteLine($"\n--- Цільова функція Z{i + 1} ---");
                Console.Write($"Введіть тип задачі для Z{i + 1} (1 - max, 2 - min): ");
                bool isMax = Console.ReadLine().Trim() == "1";
                isMaxList.Add(isMax);

                Console.WriteLine($"Введіть коефіцієнти цільової функції Z{i + 1} (через пробіл):");
                objectives.Add(ReadVector(n));
            }

            double[,] A_constr = new double[m, n];
            double[] B_constr = new double[m];
            string[] signs = new string[m];

            Console.WriteLine("\n--- Система обмежень ---");
            for (int i = 0; i < m; i++)
            {
                Console.WriteLine($"\nОбмеження {i + 1}:");
                Console.WriteLine("Введіть коефіцієнти при змінних (через пробіл):");
                double[] a = ReadVector(n);
                for (int j = 0; j < n; j++) A_constr[i, j] = a[j];

                Console.Write("Знак (<=, >= або =): ");
                signs[i] = Console.ReadLine().Trim();

                Console.Write("Вільний член (b): ");
                B_constr[i] = double.Parse(Console.ReadLine().Replace('.', ','));
            }

            Log("\nЗгенерований протокол обчислення:");
            Log("\nПошук оптимальних векторів:");

            // 2. ПОШУК ОПТИМАЛЬНИХ РОЗВ'ЯЗКІВ ДЛЯ КОЖНОЇ ФУНКЦІЇ
            List<double[]> optimalVectors = new List<double[]>();
            List<double> optimalZValues = new List<double>();

            for (int i = 0; i < k; i++)
            {
                Log($"\nПошук оптимального розвʼязку задачі лінійного програмування Z{i + 1}:");
                SolveSingleLPP(objectives[i], isMaxList[i], A_constr, B_constr, signs, n, m, i + 1, out double[] X_opt, out double Z_opt);
                optimalVectors.Add(X_opt);
                optimalZValues.Add(Z_opt);
            }

            Log("\nОтримали k=" + k + " оптимальних вектори:");
            string header = "      ";
            for (int j = 0; j < n; j++) header += $"x{j + 1,-5}";
            Log(header);

            for (int i = 0; i < k; i++)
            {
                Log($"X{i + 1}*: {string.Join("  ", optimalVectors[i].Select(x => $"{x,-4:F2}"))}");
            }

            Log("\nМатриця коефіцієнтів функцій мети:");
            Log(header);
            for (int i = 0; i < k; i++)
            {
                Log($"C{i + 1}:  {string.Join("  ", objectives[i].Select(c => $"{c,-4:F2}"))}");
            }

            // 3. РОЗРАХУНОК МАТРИЦІ МІР НЕОПТИМАЛЬНОСТІ (Q)
            Log("\nПошук матриці неоптимальних розвʼязків (Q):");
            double[,] Q = new double[k, k];
            double maxQ = 0;

            for (int i = 0; i < k; i++)
            {
                string rowQ = "";
                for (int j = 0; j < k; j++)
                {
                    double Z_current = CalculateZ(objectives[j], optimalVectors[i]);
                    double Z_ideal = optimalZValues[j];

                    Q[i, j] = Math.Abs(Z_ideal - Z_current) / Math.Abs(Z_ideal);
                    if (Q[i, j] > maxQ) maxQ = Q[i, j];

                    rowQ += $"{Q[i, j],5:F2} ";
                }
                Log(rowQ);
            }
            Log($"max = {maxQ:F2}");

            // 4. ПОБУДОВА МАТРИЧНОЇ ГРИ (A)
            Log("\nМатрична гра (Матриця А):");
            double[,] A = new double[k, k];
            for (int i = 0; i < k; i++)
            {
                string rowA = "";
                for (int j = 0; j < k; j++)
                {
                    A[i, j] = maxQ - Q[i, j];
                    rowA += $"{A[i, j],5:F2} ";
                }
                Log(rowA);
            }

            // 5. РОЗВ'ЯЗАННЯ МАТРИЧНОЇ ГРИ
            Log("\nПошук розвʼязків матричної гри");
            SolveMatrixGame(A, out double[] p, out double[] q, out double gameValue);

            Log("\nРозрахунок змішаних стратегій:");
            Log($"Стратегії 1-го гравця: {string.Join("; ", p.Select(v => $"{Math.Abs(v):F2}"))}");
            Log($"Стратегії 2-го гравця: {string.Join("; ", q.Select(v => $"{Math.Abs(v):F2}"))}");
            Log($"Остаточна ціна гри: {gameValue:F2}");

            Log($"\nВагові коефіцієнти розвʼязків: {string.Join("; ", p.Select(v => $"{Math.Abs(v):F2}"))}");

            // 6. КОМПРОМІСНИЙ РОЗВ'ЯЗОК
            double[] X_comp = new double[n];
            for (int j = 0; j < n; j++)
            {
                double sum = 0;
                for (int i = 0; i < k; i++) sum += p[i] * optimalVectors[i][j];
                X_comp[j] = sum;
            }

            Log("\nКомпромісний розвʼязок:");
            Log("             " + string.Join("  ", Enumerable.Range(1, n).Select(idx => $"x{idx,-4}")));
            Log($"X* (компр) : {string.Join("  ", X_comp.Select(x => $"{Math.Abs(x),-4:F2}"))}");

            PromptSaveToFile();
        }

        // СИМПЛЕКС-МЕТОД ДЛЯ ОДНІЄЇ ЛП
        static void SolveSingleLPP(double[] Z_coeffs, bool isMax, double[,] A_constr, double[] B_constr, string[] signs, int n, int m, int objIndex, out double[] X_opt, out double Z_opt)
        {
            double[,] table = new double[m + 1, n + 1];
            string[] rowHeaders = new string[m + 1];
            string[] colHeaders = new string[n + 1];

            for (int j = 0; j < n; j++) colHeaders[j] = $"-x{j + 1}";
            colHeaders[n] = "1";

            int y_counter = 1;
            bool hasZeroRows = false;

            for (int i = 0; i < m; i++)
            {
                double multiplier = signs[i] == ">=" ? -1.0 : 1.0;
                if (signs[i] == "=" && B_constr[i] * multiplier < 0) multiplier = -1.0;

                for (int j = 0; j < n; j++) table[i, j] = A_constr[i, j] * multiplier;
                table[i, n] = B_constr[i] * multiplier;

                if (signs[i] == "=")
                {
                    rowHeaders[i] = "0";
                    hasZeroRows = true;
                }
                else
                {
                    rowHeaders[i] = $"y{y_counter}";
                    y_counter++;
                }
            }

            rowHeaders[m] = $"Z{objIndex}";
            for (int j = 0; j < n; j++) table[m, j] = isMax ? -Z_coeffs[j] : Z_coeffs[j];
            table[m, n] = 0;

            Log("Вхідна симплекс-таблиця:");
            LogMatrixLPP(table, rowHeaders, colHeaders);

            // ВИДАЛЕННЯ НУЛЬ-РЯДКІВ (для рівнянь)
            if (hasZeroRows)
            {
                while (true)
                {
                    int colsCount = table.GetLength(1) - 1;
                    int r0 = -1;
                    for (int i = 0; i < m; i++)
                    {
                        if (rowHeaders[i] == "0") { r0 = i; break; }
                    }

                    if (r0 == -1) break;

                    int s = -1;
                    for (int j = 0; j < colsCount; j++)
                    {
                        if (Math.Abs(table[r0, j]) > 1e-9) { s = j; break; }
                    }

                    if (s == -1)
                    {
                        Log("Система обмежень є суперечливою.");
                        X_opt = new double[n]; Z_opt = 0; return;
                    }

                    table = DoSimplexMJEStep(table, r0, s);
                    SwapLPPHeaders(ref rowHeaders[r0], ref colHeaders[s]);

                    int colToDelete = -1;
                    for (int j = 0; j < table.GetLength(1); j++)
                    {
                        if (colHeaders[j] == "-0" || colHeaders[j] == "0") { colToDelete = j; break; }
                    }

                    if (colToDelete != -1)
                    {
                        table = RemoveColumn(table, colToDelete);
                        colHeaders = RemoveHeader(colHeaders, colToDelete);
                    }
                }
            }

            // ФАЗА 1: Опорний розв'язок
            while (true)
            {
                int colsCount = table.GetLength(1) - 1;
                int r = -1;
                for (int i = 0; i < table.GetLength(0) - 1; i++)
                {
                    if (table[i, colsCount] < -1e-9) { r = i; break; }
                }

                if (r == -1) break; // Опорний розв'язок знайдено

                int s = -1;
                for (int j = 0; j < colsCount; j++)
                {
                    if (table[r, j] < -1e-9) { s = j; break; }
                }

                if (s == -1)
                {
                    Log("Система суперечлива (ФАЗА 1).");
                    X_opt = new double[n]; Z_opt = 0; return;
                }

                int pivotRow = -1;
                double minRatio = double.MaxValue;
                for (int i = 0; i < table.GetLength(0) - 1; i++)
                {
                    if (table[i, s] > 1e-9)
                    {
                        double ratio = table[i, colsCount] / table[i, s];
                        if (ratio >= 0 && ratio < minRatio)
                        {
                            minRatio = ratio;
                            pivotRow = i;
                        }
                    }
                }

                if (pivotRow == -1) pivotRow = r;
                table = DoSimplexMJEStep(table, pivotRow, s);
                SwapLPPHeaders(ref rowHeaders[pivotRow], ref colHeaders[s]);
            }

            Log("Знайдено опорний розв'язок:");
            Log("Симплекс-таблиця:");
            LogMatrixLPP(table, rowHeaders, colHeaders);
            double[] currentX = ExtractX(table, rowHeaders, n);
            Log($"X = ({string.Join("; ", currentX.Select(v => $"{v:F2}"))})\n");


            // ФАЗА 2: Оптимальний розв'язок
            while (true)
            {
                int colsCount = table.GetLength(1) - 1;
                int zRow = table.GetLength(0) - 1;
                int s = -1;
                double minZ = -1e-9;
                for (int j = 0; j < colsCount; j++)
                {
                    if (table[zRow, j] < minZ) { minZ = table[zRow, j]; s = j; }
                }

                if (s == -1) break; // Оптимум знайдено

                int pivotRow = -1;
                double minRatio = double.MaxValue;
                for (int i = 0; i < zRow; i++)
                {
                    if (table[i, s] > 1e-9)
                    {
                        double ratio = table[i, colsCount] / table[i, s];
                        if (ratio >= 0 && ratio < minRatio)
                        {
                            minRatio = ratio;
                            pivotRow = i;
                        }
                    }
                }

                if (pivotRow == -1)
                {
                    Log("Функція мети не обмежена зверху.");
                    X_opt = new double[n]; Z_opt = 0; return;
                }

                table = DoSimplexMJEStep(table, pivotRow, s);
                SwapLPPHeaders(ref rowHeaders[pivotRow], ref colHeaders[s]);
            }

            Log("Знайдено оптимальний розв'язок:");
            Log("Симплекс-таблиця:");
            LogMatrixLPP(table, rowHeaders, colHeaders);

            X_opt = ExtractX(table, rowHeaders, n);
            int finalCols2 = table.GetLength(1) - 1;
            Z_opt = isMax ? table[table.GetLength(0) - 1, finalCols2] : -table[table.GetLength(0) - 1, finalCols2];

            Log($"X{objIndex}* = ({string.Join("; ", X_opt.Select(v => $"{v:F2}"))})");
            Log($"{(isMax ? "Max" : "Min")} (Z{objIndex}) = {Z_opt:F2}\n");
        }

        static double[] ExtractX(double[,] table, string[] rowHeaders, int n)
        {
            double[] X = new double[n];
            int finalCols = table.GetLength(1) - 1;
            for (int j = 0; j < n; j++)
            {
                string varName = $"x{j + 1}";
                X[j] = 0;
                for (int i = 0; i < table.GetLength(0) - 1; i++)
                {
                    string cleanRowHeader = rowHeaders[i].Replace("-", "");
                    var parts = cleanRowHeader.Split(new char[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Contains(varName))
                    {
                        X[j] = table[i, finalCols];
                        break;
                    }
                }
            }
            return X;
        }

        // МАТРИЧНА ГРА ДЛЯ ЗНАХОДЖЕННЯ ЛЯМБД
        static void SolveMatrixGame(double[,] A, out double[] p, out double[] q, out double gameValue)
        {
            int k = A.GetLength(0);

            // Пошук сідлової точки
            Log("\nМатриця А:");
            PrintMatrix(A);
            Log("Пошук сідлової точки:");

            double lowerPrice = double.MinValue;
            int lowerI = 0, lowerJ = 0;
            for (int i = 0; i < k; i++)
            {
                double minInRow = A[i, 0]; int minJ = 0;
                for (int j = 1; j < k; j++) if (A[i, j] < minInRow) { minInRow = A[i, j]; minJ = j; }
                if (minInRow > lowerPrice) { lowerPrice = minInRow; lowerI = i; lowerJ = minJ; }
            }

            double upperPrice = double.MaxValue;
            int upperI = 0, upperJ = 0;
            for (int j = 0; j < k; j++)
            {
                double maxInCol = A[0, j]; int maxI = 0;
                for (int i = 1; i < k; i++) if (A[i, j] > maxInCol) { maxInCol = A[i, j]; maxI = i; }
                if (maxInCol < upperPrice) { upperPrice = maxInCol; upperI = maxI; upperJ = j; }
            }

            Log($"Знайдено нижню ціну гри: А[{lowerI + 1}, {lowerJ + 1}] = {lowerPrice:F2}");
            Log($"Знайдено верхню ціну гри: А[{upperI + 1}, {upperJ + 1}] = {upperPrice:F2}");

            if (Math.Abs(lowerPrice - upperPrice) < 1e-6) Log("Сідлову точку знайдено!");
            else Log("Сідлову точку не знайдено!");

            Log("\nРозвʼязання матричної гри симплекс-методом");

            Log("Постановка прямої задачі:");
            Log("Z = " + string.Join(" + ", Enumerable.Range(1, k).Select(idx => $"q{idx}")) + " -> max");
            Log("при обмеженнях:");
            for (int i = 0; i < k; i++)
                Log(string.Join(" + ", Enumerable.Range(0, k).Select(j => $"{A[i, j]:F2} * q{j + 1}")) + " <= 1");
            Log(string.Join(", ", Enumerable.Range(1, k).Select(idx => $"q{idx}")) + " >= 0");

            Log("\nПостановка двоїстої задачі:");
            Log("W = " + string.Join(" + ", Enumerable.Range(1, k).Select(idx => $"p{idx}")) + " -> min");
            Log("при обмеженнях:");
            for (int j = 0; j < k; j++)
                Log(string.Join(" + ", Enumerable.Range(0, k).Select(i => $"{A[i, j]:F2} * p{i + 1}")) + " >= 1");
            Log(string.Join(", ", Enumerable.Range(1, k).Select(idx => $"p{idx}")) + " >= 0");

            double[,] table = new double[k + 1, k + 1];
            string[] rowHeaders = new string[k + 1];
            string[] colHeaders = new string[k + 1];

            for (int i = 0; i < k; i++)
            {
                for (int j = 0; j < k; j++) table[i, j] = A[i, j];
                table[i, k] = 1.0;
                rowHeaders[i] = $"p{i + 1} r{i + 1}";
                colHeaders[i] = $"t{i + 1}, -q{i + 1}";
            }
            for (int j = 0; j < k; j++) table[k, j] = -1.0;
            table[k, k] = 0.0;
            rowHeaders[k] = "1 Z";
            colHeaders[k] = "W, 1";

            Log("\nСкладено симплекс-таблицю:");
            LogMatrixLPP(table, rowHeaders, colHeaders);

            Log("Розвʼязання пари двоїстих задач:");
            while (true)
            {
                int s = -1;
                double minZ = -1e-9;
                for (int j = 0; j < k; j++)
                {
                    if (table[k, j] < minZ) { minZ = table[k, j]; s = j; }
                }
                if (s == -1) break;

                int pivotRow = -1;
                double minRatio = double.MaxValue;
                for (int i = 0; i < k; i++)
                {
                    if (table[i, s] > 1e-9)
                    {
                        double ratio = table[i, k] / table[i, s];
                        if (ratio >= 0 && ratio < minRatio)
                        {
                            minRatio = ratio;
                            pivotRow = i;
                        }
                    }
                }

                table = DoSimplexMJEStep(table, pivotRow, s);
                SwapLPPHeaders(ref rowHeaders[pivotRow], ref colHeaders[s]);
            }

            Log("\nЗнайдено оптимальні рішення двоїстих задач!");
            LogMatrixLPP(table, rowHeaders, colHeaders);

            q = new double[k];
            p = new double[k];

            for (int j = 0; j < k; j++)
            {
                string varTarget = $"q{j + 1}";
                for (int r = 0; r < k; r++)
                {
                    string cleanRow = rowHeaders[r].Replace("-", "");
                    if (cleanRow.Split(new char[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries).Contains(varTarget))
                        q[j] = table[r, k];
                }
            }

            for (int i = 0; i < k; i++)
            {
                string varTarget = $"r{i + 1}";
                for (int c = 0; c < k; c++)
                {
                    string cleanCol = colHeaders[c].Replace("-", "");
                    if (cleanCol.Split(new char[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries).Contains(varTarget))
                        p[i] = table[k, c];
                }
            }

            double Z = table[k, k];
            gameValue = 1.0 / Z;

            for (int i = 0; i < k; i++) p[i] = p[i] * gameValue;
            for (int j = 0; j < k; j++) q[j] = q[j] * gameValue;
        }

        // ДОПОМІЖНІ МЕТОДИ
        static double CalculateZ(double[] C, double[] X)
        {
            double sum = 0;
            for (int i = 0; i < C.Length; i++) sum += C[i] * X[i];
            return sum;
        }

        static double[,] DoSimplexMJEStep(double[,] matrix, int r, int s)
        {
            int rows = matrix.GetLength(0);
            int cols = matrix.GetLength(1);
            double[,] next = new double[rows, cols];
            double pivot = matrix[r, s];

            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    if (i == r && j == s) next[i, j] = 1.0;
                    else if (i == r) next[i, j] = matrix[r, j];
                    else if (j == s) next[i, j] = -matrix[i, s];
                    else next[i, j] = matrix[i, j] * pivot - matrix[i, s] * matrix[r, j];

                    next[i, j] /= pivot;
                }
            }
            return next;
        }

        static void SwapLPPHeaders(ref string rowHeader, ref string colHeader)
        {
            string[] colParts = colHeader.Split(new char[] { ',' }, 2);
            string c1 = colParts[0].Trim();
            string c2 = colParts.Length > 1 ? colParts[1].Trim().Replace("-", "") : "";

            string[] rowParts = rowHeader.Split(new char[] { ' ' }, 2);
            string r1 = rowParts[0].Trim();
            string r2 = rowParts.Length > 1 ? rowParts[1].Trim() : "";

            rowHeader = string.IsNullOrEmpty(c2) ? c1 : $"{c1} {c2}";
            colHeader = string.IsNullOrEmpty(r2) ? r1 : $"{r1}, -{r2}";
        }

        static double[,] RemoveColumn(double[,] matrix, int colIndex)
        {
            int rows = matrix.GetLength(0);
            int cols = matrix.GetLength(1);
            double[,] newMatrix = new double[rows, cols - 1];
            for (int i = 0; i < rows; i++)
            {
                int newCol = 0;
                for (int j = 0; j < cols; j++)
                {
                    if (j == colIndex) continue;
                    newMatrix[i, newCol] = matrix[i, j];
                    newCol++;
                }
            }
            return newMatrix;
        }

        static string[] RemoveHeader(string[] headers, int index)
        {
            string[] newHeaders = new string[headers.Length - 1];
            int newIdx = 0;
            for (int i = 0; i < headers.Length; i++)
            {
                if (i == index) continue;
                newHeaders[newIdx++] = headers[i];
            }
            return newHeaders;
        }

        static double[] ReadVector(int n)
        {
            double[] vector = new double[n];
            while (true)
            {
                string[] inputs = Console.ReadLine().Trim().Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (inputs.Length == n)
                {
                    bool valid = true;
                    for (int i = 0; i < n; i++)
                    {
                        if (!double.TryParse(inputs[i].Replace('.', ','), out vector[i]))
                        {
                            valid = false;
                            break;
                        }
                    }
                    if (valid) return vector;
                }
                Console.WriteLine($"Помилка: потрібно ввести рівно {n} чисел (через пробіл). Спробуйте ще раз.");
            }
        }

        static void Log(string message, bool writeLine = true)
        {
            if (writeLine)
            {
                Console.WriteLine(message);
                currentProtocol.Add(message);
            }
            else
            {
                Console.Write(message);
                if (currentProtocol.Count == 0) currentProtocol.Add("");
                currentProtocol[currentProtocol.Count - 1] += message;
            }
        }

        static void LogMatrixLPP(double[,] matrix, string[] rowHeaders, string[] colHeaders)
        {
            int rows = matrix.GetLength(0);
            int cols = matrix.GetLength(1);

            string header = "        ";
            for (int j = 0; j < cols; j++) header += $"{colHeaders[j],8} ";
            Log(header);

            for (int i = 0; i < rows; i++)
            {
                string rowStr = $"{rowHeaders[i],6} =";
                for (int j = 0; j < cols; j++) rowStr += $"{matrix[i, j],8:F2} ";
                Log(rowStr);
            }
            Log("");
        }

        static void PrintMatrix(double[,] matrix)
        {
            int rows = matrix.GetLength(0);
            int cols = matrix.GetLength(1);
            for (int i = 0; i < rows; i++)
            {
                string rowStr = " ";
                for (int j = 0; j < cols; j++) rowStr += $"{matrix[i, j],5:F2} ";
                Log(rowStr);
            }
        }

        static void PromptSaveToFile()
        {
            Console.Write("\nБажаєте зберегти цей протокол у текстовий файл? (т/н): ");
            string answer = Console.ReadLine()?.Trim().ToLower();
            if (answer == "т" || answer == "y" || answer == "так")
            {
                string filename = $"Protocol_MultiObjective_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                File.WriteAllLines(filename, currentProtocol);
                Console.WriteLine($"\nФайл успішно збережено під назвою: {filename}");
            }
        }
    }
}