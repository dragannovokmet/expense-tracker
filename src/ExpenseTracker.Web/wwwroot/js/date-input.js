// The value of a date field, or null when only a part of a date is typed. The browser reports such a field as empty,
// which would be saved as "no date". Used by every form with an optional date.
export function readDate(input) {
    return input.validity.badInput ? null : input.value;
}
