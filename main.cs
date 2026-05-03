using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

enum OrderStatus
{
    Created,
    Paid,
    Packed,
    InDelivery,
    Completed,
    Cancelled
}

static class OrderNumberGenerator
{
    private static int lastNumber = 1000;

    public static int Next() => ++lastNumber;
}

readonly struct Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency = "RUB")
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        Amount = amount;
        Currency = currency;
    }

    public static Money operator +(Money left, Money right)
    {
        if (left.Currency != right.Currency)
        {
            throw new InvalidOperationException("Валюты должны совпадать.");
        }

        return new Money(left.Amount + right.Amount, left.Currency);
    }

    public static Money operator *(Money money, int count)
    {
        return new Money(money.Amount * count, money.Currency);
    }

    public override string ToString() => $"{Amount:0.00} {Currency}";
}

class Address
{
    public string City { get; }
    public string Street { get; }
    public string House { get; }

    public Address(string city, string street, string house)
    {
        City = city;
        Street = street;
        House = house;
    }

    public override string ToString() => $"{City}, {Street}, д. {House}";
}

class Product
{
    public string Name { get; }
    public Money Price { get; private set; }
    public double WeightKg { get; }

    public Product(string name, Money price, double weightKg)
    {
        Name = name;
        Price = price;
        WeightKg = weightKg;
    }

    public void ChangePrice(Money newPrice)
    {
        Price = newPrice;
    }
}

class OrderItem
{
    public Product Product { get; }

    private int quantity;

    public int Quantity
    {
        get => quantity;
        set
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Количество должно быть положительным.");
            }

            quantity = value;
        }
    }

    public Money TotalPrice => Product.Price * Quantity;
    public double TotalWeight => Product.WeightKg * Quantity;

    public OrderItem(Product product, int quantity)
    {
        Product = product;
        Quantity = quantity;
    }

    public override string ToString() => $"{Product.Name} x {Quantity} = {TotalPrice}";
}

abstract class Delivery
{
    public Address Address { get; protected set; }

    protected Delivery(Address address)
    {
        Address = address;
    }

    public abstract string Name { get; }
    public abstract Money CalculateCost(double weightKg);

    public virtual string GetInfo()
    {
        return $"{Name}: {Address}";
    }
}

class HomeDelivery : Delivery
{
    public string CourierName { get; private set; }

    public override string Name => "Доставка на дом";

    public HomeDelivery(Address address, string courierName) : base(address)
    {
        CourierName = courierName;
    }

    public override Money CalculateCost(double weightKg)
    {
        return new Money(350 + (decimal)Math.Ceiling(weightKg) * 20);
    }

    public override string GetInfo()
    {
        return $"{base.GetInfo()}, курьер: {CourierName}";
    }
}

class PickPointDelivery : Delivery
{
    public string CompanyName { get; }
    public string PointCode { get; }

    public override string Name => "Доставка в пункт выдачи";

    public PickPointDelivery(Address address, string companyName, string pointCode) : base(address)
    {
        CompanyName = companyName;
        PointCode = pointCode;
    }

    public override Money CalculateCost(double weightKg)
    {
        return new Money(150 + (decimal)Math.Ceiling(weightKg) * 25);
    }

    public override string GetInfo()
    {
        return $"{base.GetInfo()}, компания: {CompanyName}, пункт: {PointCode}";
    }
}

class ShopDelivery : Delivery
{
    public string ShopName { get; }

    public override string Name => "Доставка в магазин";

    public ShopDelivery(Address address, string shopName) : base(address)
    {
        ShopName = shopName;
    }

    public override Money CalculateCost(double weightKg)
    {
        return new Money(0);
    }

    public override string GetInfo()
    {
        return $"{base.GetInfo()}, магазин: {ShopName}";
    }
}

class Order<TDelivery> where TDelivery : Delivery
{
    private readonly List<OrderItem> items = new();

    public int Number { get; }
    public string CustomerName { get; }
    public TDelivery Delivery { get; }
    public OrderStatus Status { get; private set; }

    public OrderItem this[int index] => items[index];
    public int Count => items.Count;
    public double Weight => items.Sum(item => item.TotalWeight);
    public Money DeliveryCost => Delivery.CalculateCost(Weight);
    public Money ProductsCost => Sum(items.Select(item => item.TotalPrice));
    public Money TotalCost => ProductsCost + DeliveryCost;

    public Order(string customerName, TDelivery delivery)
    {
        Number = OrderNumberGenerator.Next();
        CustomerName = customerName;
        Delivery = delivery;
        Status = OrderStatus.Created;
    }

    public void AddProduct(Product product, int quantity)
    {
        items.Add(new OrderItem(product, quantity));
    }

    public void Pay()
    {
        if (items.Count == 0)
        {
            throw new InvalidOperationException("Нельзя оплатить пустой заказ.");
        }

        Status = OrderStatus.Paid;
    }

    public void SendToDelivery()
    {
        if (Status != OrderStatus.Paid)
        {
            throw new InvalidOperationException("Сначала заказ нужно оплатить.");
        }

        Status = OrderStatus.InDelivery;
    }

    public void Print()
    {
        Console.WriteLine($"Заказ #{Number}, покупатель: {CustomerName}");
        Console.WriteLine(Delivery.GetInfo());

        for (int i = 0; i < items.Count; i++)
        {
            Console.WriteLine($"  {i + 1}. {items[i]}");
        }

        Console.WriteLine($"Статус: {Status}");
        Console.WriteLine($"Итого: {TotalCost}");
        Console.WriteLine();
    }

    private static Money Sum(IEnumerable<Money> prices)
    {
        Money result = new(0);

        foreach (Money price in prices)
        {
            result += price;
        }

        return result;
    }
}

class OrderCollection<TDelivery> : IEnumerable<Order<TDelivery>> where TDelivery : Delivery
{
    private readonly List<Order<TDelivery>> orders = new();

    public Order<TDelivery> this[int index] => orders[index];
    public int Count => orders.Count;

    public void Add(Order<TDelivery> order)
    {
        orders.Add(order);
    }

    public TResult[] SelectValues<TResult>(Func<Order<TDelivery>, TResult> selector)
    {
        return orders.Select(selector).ToArray();
    }

    public IEnumerator<Order<TDelivery>> GetEnumerator() => orders.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

static class OrderExtensions
{
    public static bool IsHeavy<TDelivery>(this Order<TDelivery> order, double limitKg = 10)
        where TDelivery : Delivery
    {
        return order.Weight > limitKg;
    }
}

class Program
{
    static void Main()
    {
        Product laptop = new("Ноутбук", new Money(74000), 2.1);
        Product mouse = new("Мышь", new Money(1900), 0.2);

        HomeDelivery delivery = new(
            new Address("Москва", "Лесная", "12"),
            "Алексей");

        Order<HomeDelivery> order = new("Иван Петров", delivery);
        order.AddProduct(laptop, 1);
        order.AddProduct(mouse, 2);
        order.Pay();
        order.SendToDelivery();

        OrderCollection<HomeDelivery> orders = new();
        orders.Add(order);

        orders[0].Print();

        string[] numbers = orders.SelectValues(item => $"#{item.Number}");
        Console.WriteLine("Номера заказов: " + string.Join(", ", numbers));
        Console.WriteLine("Заказ тяжелый: " + order.IsHeavy());

        Delivery pickPoint = new PickPointDelivery(
            new Address("Москва", "Тверская", "7"),
            "PickPoint",
            "PVZ-102");

        Delivery shop = new ShopDelivery(
            new Address("Москва", "Арбат", "20"),
            "Магазин на Арбате");

        Console.WriteLine(pickPoint.GetInfo());
        Console.WriteLine(shop.GetInfo());
    }
}
