using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Net;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllersWithViews();


builder.Services.AddScoped<IContractRepository, ContractRepository>();

var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Contract}/{action=Index}/{id?}");

app.Run();

public class Contract
{
    public int Id { get; set; }

    [Required(ErrorMessage = "ФИО обязательно")]
    [RegularExpression(@"^[А-ЯЁ][а-яё]+\s[А-ЯЁ][а-яё]+\s[А-ЯЁ][а-яё]+$",
        ErrorMessage = "Введите три слова, каждое с большой буквы")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "IP-адрес обязателен")]
    [CustomIpAddress(ErrorMessage = "Некорректный IP-адрес")]
    public string IpAddress { get; set; } = "";

    [Required(ErrorMessage = "Тип услуги обязателен")]
    public string ServiceType { get; set; } = "";

    [Required(ErrorMessage = "Дата обязательна")]
    [DataType(DataType.Date)]
    [CustomDateValidation(ErrorMessage = "Дата не может быть в будущем")]
    public DateTime ContractDate { get; set; } = DateTime.Today;

    public bool IsActive { get; set; } = true;
}


public class CustomIpAddressAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value == null) return new ValidationResult("Введите IP-адрес");
        string ip = value.ToString()!;
        if (IPAddress.TryParse(ip, out _))
        {
            var parts = ip.Split('.');
            if (parts.Length == 4 && parts.All(p => byte.TryParse(p, out _)))
                return ValidationResult.Success;
        }
        return new ValidationResult(ErrorMessage);
    }
}


public class CustomDateValidationAttribute : ValidationAttribute
{
    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is DateTime date && date > DateTime.Today)
            return new ValidationResult(ErrorMessage);
        return ValidationResult.Success;
    }
}

public interface IContractRepository
{
    IEnumerable<Contract> GetAll();
    Contract? GetById(int id);
    void Add(Contract contract);
    void Update(Contract contract);
    void ToggleStatus(int id);
}

public class ContractRepository : IContractRepository
{
    private static List<Contract> _contracts = new();
    private static int _nextId = 1;


    static ContractRepository()
    {
        _contracts.Add(new Contract
        {
            Id = _nextId++,
            FullName = "Иванов Иван Иванович",
            IpAddress = "192.168.1.10",
            ServiceType = "internet",
            ContractDate = DateTime.Today.AddMonths(-3),
            IsActive = true
        });

        _contracts.Add(new Contract
        {
            Id = _nextId++,
            FullName = "Петров Петр Петрович",
            IpAddress = "10.0.0.5",
            ServiceType = "video",
            ContractDate = DateTime.Today.AddMonths(-1),
            IsActive = false
        });

        _contracts.Add(new Contract
        {
            Id = _nextId++,
            FullName = "Сидорова Анна Михайловна",
            IpAddress = "172.16.0.22",
            ServiceType = "ip-telephony",
            ContractDate = DateTime.Today.AddDays(-10),
            IsActive = true
        });
    }

    public IEnumerable<Contract> GetAll() => _contracts.OrderBy(c => c.Id);
    public Contract? GetById(int id) => _contracts.FirstOrDefault(c => c.Id == id);

    public void Add(Contract contract)
    {
        contract.Id = _nextId++;
        _contracts.Add(contract);
    }

    public void Update(Contract contract)
    {
        var existing = GetById(contract.Id);
        if (existing != null)
        {
            existing.FullName = contract.FullName;
            existing.IpAddress = contract.IpAddress;
            existing.ServiceType = contract.ServiceType;
            existing.ContractDate = contract.ContractDate;
        }
    }

    public void ToggleStatus(int id)
    {
        var contract = GetById(id);
        if (contract != null)
            contract.IsActive = !contract.IsActive;
    }
}

public class ContractController : Controller
{
    private readonly IContractRepository _repository;

    public ContractController(IContractRepository repository)
    {
        _repository = repository;
    }


    public IActionResult Index()
    {
        return View(_repository.GetAll());
    }


    [HttpPost]
    public IActionResult ToggleStatus(int id)
    {
        _repository.ToggleStatus(id);
        return RedirectToAction(nameof(Index));
    }

    
    public IActionResult Edit(int? id)
    {
        if (id.HasValue)
        {
            var contract = _repository.GetById(id.Value);
            if (contract == null)
                return NotFound();
            return View(contract);
        }
        return View(new Contract { ContractDate = DateTime.Today });
    }

    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(Contract contract)
    {
        if (ModelState.IsValid)
        {
            if (contract.Id == 0)
                _repository.Add(contract);
            else
                _repository.Update(contract);
            return RedirectToAction(nameof(Index));
        }
        return View(contract);
    }
}