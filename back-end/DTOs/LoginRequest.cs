using System;
using System.ComponentModel.DataAnnotations;

namespace Fundraiser.DTOs;

public record LoginRequest
(   [Required] string Identifier,
    [Required] string Password
);
