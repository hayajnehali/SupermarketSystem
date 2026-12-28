namespace Central.Application.Procurement.Suppliers.Models;

/// <summary>
/// The part of a supplier that a use case loads: what its Domain rule reads or changes, and no other.
/// Prices and identifiers are loaded for one product through their own methods.
/// </summary>
public enum SupplierParts { None, Contacts, ReturnTerms }
