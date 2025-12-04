using System;
using System.Linq;

namespace ConsoleApp1
{
    /// <summary>
    /// 平滑函数使用示例
    /// </summary>
    public class SmoothingExample
    {
        public static void RunExample()
        {
            Console.WriteLine("=== 数据平滑拟合示例 ===\n");

            // 生成示例数据：y = x^2 + 噪声
            int n = 20;
            double[] x = new double[n];
            double[] y = new double[n];
            Random random = new Random(42);
            
            for (int i = 0; i < n; i++)
            {
                x[i] = i;
                y[i] = i * i + random.NextDouble() * 20; // 添加噪声
            }

            Console.WriteLine("原始数据（前5个点）：");
            for (int i = 0; i < 5; i++)
            {
                Console.WriteLine($"x={x[i]:F2}, y={y[i]:F2}");
            }
            Console.WriteLine();

            // 1. 多项式拟合
            Console.WriteLine("1. 多项式拟合（次数=2）：");
            double[] coeffs = SmoothingFunction.PolynomialFit(x, y, degree: 2);
            Console.WriteLine($"拟合系数: y = {coeffs[0]:F4} + {coeffs[1]:F4}*x + {coeffs[2]:F4}*x²");
            
            double[] fittedY1 = new double[n];
            for (int i = 0; i < n; i++)
            {
                fittedY1[i] = SmoothingFunction.EvaluatePolynomial(coeffs, x[i]);
            }
            double r2_1 = SmoothingFunction.CalculateR2(x, y, fittedY1);
            Console.WriteLine($"R² = {r2_1:F4}\n");

            // 2. 移动平均
            Console.WriteLine("2. 移动平均（窗口大小=5）：");
            var (x2, y2) = SmoothingFunction.MovingAverage(x, y, windowSize: 5);
            Console.WriteLine("平滑后数据（前5个点）：");
            for (int i = 0; i < 5; i++)
            {
                Console.WriteLine($"x={x2[i]:F2}, y={y2[i]:F2}");
            }
            Console.WriteLine();

            // 3. 指数平滑
            Console.WriteLine("3. 指数平滑（alpha=0.3）：");
            var (x3, y3) = SmoothingFunction.ExponentialSmoothing(x, y, alpha: 0.3);
            Console.WriteLine("平滑后数据（前5个点）：");
            for (int i = 0; i < 5; i++)
            {
                Console.WriteLine($"x={x3[i]:F2}, y={y3[i]:F2}");
            }
            Console.WriteLine();

            // 4. Savitzky-Golay滤波器
            Console.WriteLine("4. Savitzky-Golay滤波器（窗口=7，次数=2）：");
            var (x4, y4) = SmoothingFunction.SavitzkyGolay(x, y, windowSize: 7, polyOrder: 2);
            Console.WriteLine("平滑后数据（前5个点）：");
            for (int i = 0; i < 5; i++)
            {
                Console.WriteLine($"x={x4[i]:F2}, y={y4[i]:F2}");
            }
            Console.WriteLine();

            // 5. 样条插值
            Console.WriteLine("5. 线性样条插值（重采样到50个点）：");
            double[] newX = Enumerable.Range(0, 50).Select(i => i * 19.0 / 49).ToArray();
            double[] newY = SmoothingFunction.LinearSpline(x, y, newX);
            Console.WriteLine("重采样后数据（前5个点）：");
            for (int i = 0; i < 5; i++)
            {
                Console.WriteLine($"x={newX[i]:F2}, y={newY[i]:F2}");
            }
        }
    }
}

