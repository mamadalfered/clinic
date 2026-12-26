using Clinic.Application.Common.Authorization;
using Clinic.Application.Features.Care.DTOs;
using Clinic.Core.Common;
using Clinic.Core.Common.Security;
using Clinic.Core.Features.Care.Entities;
using Clinic.Core.Features.Care.Interfaces.Repositories;
using Clinic.Core.Interfaces.Repositories;

namespace Clinic.Application.Features.Care.UseCases;

/// <summary>ثبت هزینهٔ کلینیک.</summary>
public sealed class AddExpenseUseCase
{
    private readonly IExpenseRepository _expenses;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public AddExpenseUseCase(IExpenseRepository expenses, IUnitOfWork unitOfWork, ICurrentUser currentUser)
    {
        _expenses = expenses;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<ExpenseDto> ExecuteAsync(AddExpenseRequest request, CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.RequirePermission(PermissionKeys.BillingWrite);
        var expense = Expense.Create(request.Category, request.Amount, request.Description,
            request.SpentAt ?? DateTime.UtcNow, userId, DateTime.UtcNow);
        await _expenses.AddAsync(expense, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return CareMapper.ToDto(expense);
    }
}

/// <summary>فهرست هزینه‌ها در بازهٔ تاریخ.</summary>
public sealed class ListExpensesUseCase
{
    private readonly IExpenseRepository _expenses;
    private readonly ICurrentUser _currentUser;

    public ListExpensesUseCase(IExpenseRepository expenses, ICurrentUser currentUser)
    {
        _expenses = expenses;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<ExpenseDto>> ExecuteAsync(DateTime? fromUtc, DateTime? toUtc,
        CancellationToken cancellationToken = default)
    {
        _currentUser.RequirePermission(PermissionKeys.BillingRead);
        var from = fromUtc ?? DateTime.UtcNow.AddYears(-1);
        var to = toUtc ?? DateTime.UtcNow.AddDays(1);
        var items = await _expenses.ListAsync(from, to, cancellationToken);
        return items.Select(CareMapper.ToDto).ToList();
    }
}
