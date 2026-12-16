// Keyboard behaviour of the confirm dialog: focus moves in, Tab stays inside, Escape cancels,
// and on close the focus goes back to the control that opened it.
const focusable = 'button:not([disabled]), [href], input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';

export function open(dialog, dotNetRef) {
    const opener = document.activeElement;

    const onKeyDown = event => {
        if (event.key === 'Escape') {
            event.preventDefault();
            dotNetRef.invokeMethodAsync('CancelFromKeyboard');
            return;
        }
        if (event.key !== 'Tab') {
            return;
        }
        const items = [...dialog.querySelectorAll(focusable)];
        if (items.length === 0) {
            return;
        }
        const first = items[0];
        const last = items[items.length - 1];
        const active = document.activeElement;
        if (!dialog.contains(active)) {
            event.preventDefault();
            first.focus();
        } else if (event.shiftKey && (active === first || active === dialog)) {
            event.preventDefault();
            last.focus();
        } else if (!event.shiftKey && active === last) {
            event.preventDefault();
            first.focus();
        }
    };

    document.addEventListener('keydown', onKeyDown);
    dialog.focus();

    return {
        dispose() {
            document.removeEventListener('keydown', onKeyDown);
            if (opener && opener.isConnected) {
                opener.focus();
            }
        }
    };
}
