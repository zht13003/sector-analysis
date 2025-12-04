using System;
using System.Collections.Generic;
using System.Linq;

namespace ConsoleApp1
{
    /// <summary>
    /// 数据平滑拟合类，提供多种平滑方法
    /// </summary>
    public class SmoothingFunction
    {
        /// <summary>
        /// 多项式拟合：使用最小二乘法拟合多项式
        /// </summary>
        /// <param name="x">自变量数组</param>
        /// <param name="y">因变量数组</param>
        /// <param name="degree">多项式次数</param>
        /// <returns>拟合系数数组，系数按从低次到高次排列</returns>
        public static double[] PolynomialFit(double[] x, double[] y, int degree)
        {
            if (x.Length != y.Length)
                throw new ArgumentException("x和y数组长度必须相等");
            if (degree < 0 || degree >= x.Length)
                throw new ArgumentException($"多项式次数必须介于0和{x.Length - 1}之间");

            int n = x.Length;
            int m = degree + 1;

            // 构建范德蒙德矩阵
            double[,] A = new double[n, m];
            for (int i = 0; i < n; i++)
            {
                double power = 1.0;
                for (int j = 0; j < m; j++)
                {
                    A[i, j] = power;
                    power *= x[i];
                }
            }

            // 使用最小二乘法求解：A^T * A * coeffs = A^T * y
            double[,] AtA = new double[m, m];
            double[] Aty = new double[m];

            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < m; j++)
                {
                    double sum = 0;
                    for (int k = 0; k < n; k++)
                        sum += A[k, i] * A[k, j];
                    AtA[i, j] = sum;
                }
            }

            for (int i = 0; i < m; i++)
            {
                double sum = 0;
                for (int k = 0; k < n; k++)
                    sum += A[k, i] * y[k];
                Aty[i] = sum;
            }

            // 使用高斯消元法求解线性方程组
            return GaussianElimination(AtA, Aty);
        }

        /// <summary>
        /// 计算多项式在某点的值
        /// </summary>
        public static double EvaluatePolynomial(double[] coeffs, double x)
        {
            double result = 0;
            double power = 1;
            for (int i = 0; i < coeffs.Length; i++)
            {
                result += coeffs[i] * power;
                power *= x;
            }
            return result;
        }

        /// <summary>
        /// 移动平均平滑
        /// </summary>
        /// <param name="x">自变量数组</param>
        /// <param name="y">因变量数组</param>
        /// <param name="windowSize">窗口大小（必须是奇数）</param>
        /// <returns>平滑后的x和y数组</returns>
        public static (double[] x, double[] y) MovingAverage(double[] x, double[] y, int windowSize)
        {
            if (x.Length != y.Length)
                throw new ArgumentException("x和y数组长度必须相等");
            if (windowSize % 2 == 0 || windowSize < 1)
                throw new ArgumentException("窗口大小必须是奇数");

            int n = y.Length;
            double[] smoothedY = new double[n];
            int halfWindow = windowSize / 2;

            for (int i = 0; i < n; i++)
            {
                int start = Math.Max(0, i - halfWindow);
                int end = Math.Min(n - 1, i + halfWindow);
                int count = end - start + 1;

                double sum = 0;
                for (int j = start; j <= end; j++)
                    sum += y[j];
                smoothedY[i] = sum / count;
            }

            return (x, smoothedY);
        }

        /// <summary>
        /// 指数平滑
        /// </summary>
        /// <param name="x">自变量数组</param>
        /// <param name="y">因变量数组</param>
        /// <param name="alpha">平滑系数（0-1之间，越大越不平滑）</param>
        /// <returns>平滑后的x和y数组</returns>
        public static (double[] x, double[] y) ExponentialSmoothing(double[] x, double[] y, double alpha)
        {
            if (x.Length != y.Length)
                throw new ArgumentException("x和y数组长度必须相等");
            if (alpha < 0 || alpha > 1)
                throw new ArgumentException("平滑系数必须在0-1之间");

            int n = y.Length;
            double[] smoothedY = new double[n];
            smoothedY[0] = y[0];

            for (int i = 1; i < n; i++)
            {
                smoothedY[i] = alpha * y[i] + (1 - alpha) * smoothedY[i - 1];
            }

            return (x, smoothedY);
        }

        /// <summary>
        /// Savitzky-Golay滤波器：使用滑动窗口多项式拟合
        /// </summary>
        /// <param name="x">自变量数组</param>
        /// <param name="y">因变量数组</param>
        /// <param name="windowSize">窗口大小（必须是奇数）</param>
        /// <param name="polyOrder">多项式次数</param>
        /// <returns>平滑后的x和y数组</returns>
        public static (double[] x, double[] y) SavitzkyGolay(double[] x, double[] y, int windowSize, int polyOrder)
        {
            if (x.Length != y.Length)
                throw new ArgumentException("x和y数组长度必须相等");
            if (windowSize % 2 == 0 || windowSize < polyOrder + 1)
                throw new ArgumentException("窗口大小必须是奇数且大于多项式次数");

            int n = y.Length;
            double[] smoothedY = new double[n];
            int halfWindow = windowSize / 2;

            for (int i = 0; i < n; i++)
            {
                int start = Math.Max(0, i - halfWindow);
                int end = Math.Min(n - 1, i + halfWindow);
                int count = end - start + 1;

                // 在窗口内进行多项式拟合
                double[] windowX = new double[count];
                double[] windowY = new double[count];
                for (int j = 0; j < count; j++)
                {
                    windowX[j] = x[start + j];
                    windowY[j] = y[start + j];
                }

                // 对窗口内数据进行多项式拟合
                double[] coeffs = PolynomialFit(windowX, windowY, Math.Min(polyOrder, count - 1));
                smoothedY[i] = EvaluatePolynomial(coeffs, x[i]);
            }

            return (x, smoothedY);
        }

        /// <summary>
        /// 线性样条插值：在每个区间内使用线性插值
        /// </summary>
        /// <param name="x">自变量数组（必须已排序）</param>
        /// <param name="y">因变量数组</param>
        /// <param name="newX">新的自变量数组</param>
        /// <returns>插值后的y值数组</returns>
        public static double[] LinearSpline(double[] x, double[] y, double[] newX)
        {
            if (x.Length != y.Length)
                throw new ArgumentException("x和y数组长度必须相等");
            if (x.Length < 2)
                throw new ArgumentException("至少需要2个数据点");

            int n = newX.Length;
            double[] newY = new double[n];

            for (int i = 0; i < n; i++)
            {
                double xi = newX[i];

                // 查找xi所在的区间
                int idx = 0;
                if (xi <= x[0])
                    idx = 0;
                else if (xi >= x[x.Length - 1])
                    idx = x.Length - 2;
                else
                {
                    for (int j = 0; j < x.Length - 1; j++)
                    {
                        if (xi >= x[j] && xi <= x[j + 1])
                        {
                            idx = j;
                            break;
                        }
                    }
                }

                // 线性插值
                double x1 = x[idx];
                double x2 = x[idx + 1];
                double y1 = y[idx];
                double y2 = y[idx + 1];

                if (Math.Abs(x2 - x1) < 1e-10)
                    newY[i] = y1;
                else
                    newY[i] = y1 + (y2 - y1) * (xi - x1) / (x2 - x1);
            }

            return newY;
        }

        /// <summary>
        /// 对数据进行重采样和平滑处理
        /// </summary>
        /// <param name="x">原始自变量数组</param>
        /// <param name="y">原始因变量数组</param>
        /// <param name="numPoints">重采样的点数</param>
        /// <param name="method">平滑方法</param>
        /// <returns>重采样后的x和y数组</returns>
        public static (double[] x, double[] y) Resample(double[] x, double[] y, int numPoints, string method = "linear")
        {
            if (x.Length != y.Length)
                throw new ArgumentException("x和y数组长度必须相等");
            if (numPoints < 2)
                throw new ArgumentException("重采样点数至少为2");

            double[] newX = new double[numPoints];
            double minX = x.Min();
            double maxX = x.Max();
            for (int i = 0; i < numPoints; i++)
            {
                newX[i] = minX + (maxX - minX) * i / (numPoints - 1);
            }

            double[] newY = null;
            if (method == "linear")
            {
                newY = LinearSpline(x, y, newX);
            }
            else
            {
                throw new ArgumentException($"不支持的插值方法: {method}");
            }

            return (newX, newY);
        }

        /// <summary>
        /// 高斯消元法求解线性方程组
        /// </summary>
        private static double[] GaussianElimination(double[,] A, double[] b)
        {
            int n = b.Length;
            double[,] augmented = new double[n, n + 1];

            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                    augmented[i, j] = A[i, j];
                augmented[i, n] = b[i];
            }

            // 前向消元
            for (int i = 0; i < n; i++)
            {
                // 查找主元
                int maxRow = i;
                for (int k = i + 1; k < n; k++)
                {
                    if (Math.Abs(augmented[k, i]) > Math.Abs(augmented[maxRow, i]))
                        maxRow = k;
                }

                // 交换行
                for (int k = i; k <= n; k++)
                {
                    double temp = augmented[maxRow, k];
                    augmented[maxRow, k] = augmented[i, k];
                    augmented[i, k] = temp;
                }

                // 消元
                for (int k = i + 1; k < n; k++)
                {
                    double factor = augmented[k, i] / augmented[i, i];
                    for (int j = i; j <= n; j++)
                        augmented[k, j] -= factor * augmented[i, j];
                }
            }

            // 回代
            double[] x = new double[n];
            for (int i = n - 1; i >= 0; i--)
            {
                x[i] = augmented[i, n];
                for (int j = i + 1; j < n; j++)
                    x[i] -= augmented[i, j] * x[j];
                x[i] /= augmented[i, i];
            }

            return x;
        }

        /// <summary>
        /// 计算拟合的R²值（决定系数）
        /// </summary>
        /// <param name="x">自变量数组</param>
        /// <param name="y">原始因变量数组</param>
        /// <param name="fittedY">拟合后的因变量数组</param>
        /// <returns>R²值</returns>
        public static double CalculateR2(double[] x, double[] y, double[] fittedY)
        {
            if (x.Length != y.Length || x.Length != fittedY.Length)
                throw new ArgumentException("数组长度必须相等");

            double meanY = y.Average();
            double ssTot = 0;  // 总平方和
            double ssRes = 0;  // 残差平方和

            for (int i = 0; i < y.Length; i++)
            {
                ssTot += Math.Pow(y[i] - meanY, 2);
                ssRes += Math.Pow(y[i] - fittedY[i], 2);
            }

            return 1 - ssRes / ssTot;
        }
    }
}

