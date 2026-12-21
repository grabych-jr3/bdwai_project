using System.ComponentModel.DataAnnotations;
using DormTickets.Api.Entities;

namespace DormTickets.Api.Dtos;

public record TicketStatusChangeDto(
    [EnumDataType(typeof(TicketStatus), ErrorMessage = "Niepoprawny status zgłoszenia.")] TicketStatus Status);
