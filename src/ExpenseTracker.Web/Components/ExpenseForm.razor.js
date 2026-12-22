// The amount field does not accept a third decimal when it is typed (US-EXP-01/AC16). A pasted value is not
// stopped here: it is reported by the form, so the user sees what was wrong (AC17).
export function limitDecimals(input) {
    const onBeforeInput = event => {
        if (event.inputType !== 'insertText' || event.data === null) {
            return;
        }

        const start = input.selectionStart ?? input.value.length;
        const end = input.selectionEnd ?? input.value.length;
        const next = input.value.slice(0, start) + event.data + input.value.slice(end);

        if (/[.,][0-9]{3,}/.test(next)) {
            event.preventDefault();
        }
    };

    input.addEventListener('beforeinput', onBeforeInput);

    return {
        dispose() {
            input.removeEventListener('beforeinput', onBeforeInput);
        }
    };
}

// The value of a date field, or null when only a part of a date is typed. The browser reports such a field as empty,
// which would be saved as "no date".
export function readDate(input) {
    return input.validity.badInput ? null : input.value;
}
