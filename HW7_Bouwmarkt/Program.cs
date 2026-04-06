using System;
using System.Collections.Generic;

enum EventType { Arrival, Finish }

class Customer
{
    public long ArrivalTime;
    public long ProductsNum;
}

public interface IHeapItem
{
    void SetHeapIndex(int Index);
}


class MinHeap<T> where T : IComparable<T>, IHeapItem
{
    private List<T> Items = new List<T>();

    public int Count
    {
        get { return Items.Count; }
    }

    public void Add(T Item)
    {
        Items.Add(Item);
        int Index = Items.Count - 1;
        Item.SetHeapIndex(Index);
        BubbleUp(Index);
    }
    

    public T RemoveMin()
    {
        if (Items.Count == 0)
            throw new InvalidOperationException("Heap is empty");

        T Root = Items[0];
        int LastIndex = Items.Count - 1;
        T LastItem = Items[LastIndex];
        Items[0] = LastItem;
        LastItem.SetHeapIndex(0);
        Items.RemoveAt(LastIndex);

        if (Items.Count > 0)
            BubbleDown(0);

        return Root;
    }

    private void BubbleUp(int Index)
    {
        while (Index > 0)
        {
            int ParentIndex = (Index - 1) / 2;
            if (Items[Index].CompareTo(Items[ParentIndex]) < 0)
            {
                Swap(Index, ParentIndex);
                Index = ParentIndex;
            }
            else
            {
                break;
            }
        }
    }

    private void BubbleDown(int Index)
    {
        int LastIndex = Items.Count - 1;
        while (true)
        {
            int LeftChild = Index * 2 + 1;
            int RightChild = Index * 2 + 2;
            int Smallest = Index;

            if (LeftChild <= LastIndex && Items[LeftChild].CompareTo(Items[Smallest]) < 0)
                Smallest = LeftChild;

            if (RightChild <= LastIndex && Items[RightChild].CompareTo(Items[Smallest]) < 0)
                Smallest = RightChild;

            if (Smallest == Index)
                break;

            Swap(Index, Smallest);
            Index = Smallest;
        }
    }

    private void Swap(int A, int B)
    {
        T Temp = Items[A];
        Items[A] = Items[B];
        Items[B] = Temp;

        Items[A].SetHeapIndex(A);
        Items[B].SetHeapIndex(B);
    }
}

class Event : IComparable<Event>, IHeapItem
{
    public long Time;
    public EventType Type;
    public Customer Customer;
    public int Cashier;
    private int HeapIndex;

    public int CompareTo(Event ExtraEvent)
    {
        if (Time != ExtraEvent.Time)
            return Time.CompareTo(ExtraEvent.Time);

        if (Type == EventType.Arrival && ExtraEvent.Type == EventType.Finish)
            return -1;
        if (Type == EventType.Finish && ExtraEvent.Type == EventType.Arrival)
            return 1;

        // Tie-breaker: Use cashier index if all else is equal
        return Cashier.CompareTo(ExtraEvent.Cashier);
    }

    public void SetHeapIndex(int Index)
    {
        HeapIndex = Index;
    }

    public int GetHeapIndex()
    {
        return HeapIndex;
    }
}


class Program
{
    static void Main()
    {
        string[] FirstLine = Console.ReadLine().Split();
        int K = int.Parse(FirstLine[0]); // Cashiers
        int N = int.Parse(FirstLine[1]); // Customers
        string Mode = FirstLine[2];

        long[] Speeds = new long[K];
        bool[] IsBusy = new bool[K];
        long[] FinishTimes = new long[K];

        for (int I = 0; I < K; I++)
        {
            Speeds[I] = long.Parse(Console.ReadLine());
            IsBusy[I] = false;
        }

        List<Customer> Customers = new List<Customer>();
        for (int I = 0; I < N; I++)
        {
            string[] Parts = Console.ReadLine().Split();
            Customers.Add(new Customer
            {
                ArrivalTime = long.Parse(Parts[0]),
                ProductsNum = long.Parse(Parts[1])
            });
        }

        Queue<Customer>[] Queues = new Queue<Customer>[K];
        for (int I = 0; I < K; I++)
        {
            Queues[I] = new Queue<Customer>();
        }

        MinHeap<Event> MainQueue = new MinHeap<Event>();
        foreach (Customer Cust in Customers)
        {
            MainQueue.Add(new Event
            {
                Time = Cust.ArrivalTime,
                Type = EventType.Arrival,
                Customer = Cust
            });
        }

        while (MainQueue.Count > 0)
        {
            Event CurrentEvent = MainQueue.RemoveMin();

            long CurrentTime = CurrentEvent.Time;

            if (CurrentEvent.Type == EventType.Arrival)
            {
                int Chosen = 0;
                int Shortest = Queues[0].Count + (IsBusy[0] ? 1 : 0);
                for (int I = 1; I < K; I++)
                {
                    int Length = Queues[I].Count + (IsBusy[I] ? 1 : 0);
                    if (Length < Shortest)
                    {
                        Shortest = Length;
                        Chosen = I;
                    }
                }

                Queues[Chosen].Enqueue(CurrentEvent.Customer);
                ConsoleWrite(Mode, $"{CurrentTime}: enqueue {Chosen}");

                if (!IsBusy[Chosen])
                {
                    Customer NextCustomer = Queues[Chosen].Dequeue();
                    IsBusy[Chosen] = true;

                    long FinishTime = CurrentTime + NextCustomer.ProductsNum * Speeds[Chosen];
                    FinishTimes[Chosen] = FinishTime;

                    ConsoleWrite(Mode, $"{CurrentTime}: start {Chosen}");

                    MainQueue.Add(new Event
                    {
                        Time = FinishTime,
                        Type = EventType.Finish,
                        Cashier = Chosen
                    });
                }
            }
            else if (CurrentEvent.Type == EventType.Finish)
            {
                int Cashier = CurrentEvent.Cashier;
                ConsoleWrite(Mode, $"{CurrentTime}: finish {Cashier}");

                if (Queues[Cashier].Count > 0)
                {
                    Customer NextCustomer = Queues[Cashier].Dequeue();
                    long FinishTime = CurrentTime + NextCustomer.ProductsNum * Speeds[Cashier];
                    FinishTimes[Cashier] = FinishTime;

                    ConsoleWrite(Mode, $"{CurrentTime}: start {Cashier}");

                    MainQueue.Add(new Event
                    {
                        Time = FinishTime,
                        Type = EventType.Finish,
                        Cashier = Cashier
                    });
                }
                else
                {
                    IsBusy[Cashier] = false;
                }
            }
        }

        long LastTime = -1;
        int LastCashier = -1;
        for (int I = 0; I < K; I++)
        {
            if (FinishTimes[I] >= LastTime)
            {
                LastTime = FinishTimes[I];
                LastCashier = I;
            }
        }

        Console.WriteLine($"{LastTime + 1}: close {LastCashier}");
    }

    static void ConsoleWrite(string Mode, string Text)
    {
        if (Mode == "F")
            Console.WriteLine(Text);
    }
}
