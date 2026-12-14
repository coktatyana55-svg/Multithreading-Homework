using System.Numerics;

namespace MultithreadingHomework;

internal sealed class NumberGenerator : IDisposable
{
    private readonly CancellationTokenSource cancellation = new();
    private readonly ManualResetEventSlim pause = new(true);
    private readonly Thread thread;

    public NumberGenerator(bool fibonacci, BigInteger lower, BigInteger? upper,
                           Action<BigInteger> publish, Action completed)
    {
        thread = new Thread(() =>
        {
            try
            {
                if (fibonacci)
                    GenerateFibonacci(lower, upper, publish);
                else
                    GeneratePrimes(lower, upper, publish);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                completed();
            }
        }) { IsBackground = true };
    }

    public bool IsRunning => thread.IsAlive;

    public void Start() => thread.Start();

    /*
    Завдання 3
    Додайте до другого завдання кнопки для повної зупинки кожного з потоків.
    Одна кнопка на один потік. Якщо користувач натиснув на кнопку зупинки,
    потік повністю припиняє свою роботу.
    */
    public void Stop()
    {
        cancellation.Cancel();
        pause.Set();
        if (thread.IsAlive)
            thread.Join();
    }

    /*
    Завдання 4
    Додайте до третього завдання кнопки для призупинення і відновлення кожного з потоків.
    Наприклад, користувач може призупинити генерацію чисел Фібоначчі після натискання
    на кнопку. Продовження генерації можливе після натискання на іншу кнопку.
    */
    public void Pause() => pause.Reset();
    public void Resume() => pause.Set();

    private void CheckState()
    {
        cancellation.Token.ThrowIfCancellationRequested();
        pause.Wait(cancellation.Token);
        cancellation.Token.ThrowIfCancellationRequested();
    }

    private void Publish(BigInteger value, Action<BigInteger> publish)
    {
        CheckState();
        publish(value);
        if (cancellation.Token.WaitHandle.WaitOne(40))
            cancellation.Token.ThrowIfCancellationRequested();
    }

    /*
    Завдання 1
    Створіть віконний додаток, що генерує набір простих чисел у діапазоні,
    зазначеному користувачем. Якщо не вказано нижню межу, потік з стартує з 2.
    Якщо не вказано верхню межу, генерування відбувається до завершення програми.
    Використовуйте механізм потоків. Числа повинні відображатися у віконному інтерфейсі.
    */
    private void GeneratePrimes(BigInteger lower, BigInteger? upper, Action<BigInteger> publish)
    {
        for (BigInteger number = BigInteger.Max(2, lower); upper == null || number <= upper; number++)
        {
            CheckState();
            if (IsPrime(number))
                Publish(number, publish);
        }
    }

    private bool IsPrime(BigInteger number)
    {
        if (number == 2) return true;
        if (number < 2 || number.IsEven) return false;

        for (BigInteger divisor = 3; divisor * divisor <= number; divisor += 2)
        {
            CheckState();
            if (number % divisor == 0) return false;
        }
        return true;
    }

    /*
    Завдання 2
    Додайте до першого завдання потік, що генерує набір чисел Фібоначчі.
    Числа повинні відображатися у віконному інтерфейсі.
    */
    private void GenerateFibonacci(BigInteger lower, BigInteger? upper, Action<BigInteger> publish)
    {
        BigInteger a = 0;
        BigInteger b = 1;

        while (upper == null || a <= upper)
        {
            CheckState();
            if (a >= lower)
                Publish(a, publish);
            (a, b) = (b, a + b);
        }
    }

    public void Dispose()
    {
        Stop();
        pause.Dispose();
        cancellation.Dispose();
    }
}
