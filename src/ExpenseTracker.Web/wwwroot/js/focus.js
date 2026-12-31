// Loaded with the page and not on first use, so it works also when the connection is lost: a failed save needs it.
window.expenseTracker = {
    // Moves the focus only when it is lost: the element that had it is gone (the browser then says "body") or disabled
    // (Firefox still names it). When the user is somewhere else already, nothing is taken away. An element that is not
    // on the page arrives here as null.
    focusIfLost(element) {
        const active = document.activeElement;
        if (!active || active === document.body || active.disabled) {
            element?.focus();
        }
    },

    // The same for the title of the page, for a component that is on many pages. A title takes the focus only with a
    // tabindex, and not every page gives it one.
    focusTitleIfLost() {
        const title = document.querySelector("h1");
        if (title && !title.hasAttribute("tabindex")) {
            title.tabIndex = -1;
        }

        this.focusIfLost(title);
    }
};
