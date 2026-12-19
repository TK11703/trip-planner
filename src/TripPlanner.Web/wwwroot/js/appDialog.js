const active = new Map();

// Opens a native modal <dialog>: the browser traps focus, makes the page inert, and handles stacking.
export function open(id, dialog, dotNet) {
    release(id);

    const opener = document.activeElement;
    const onCancel = (event) => {
        // Escape: let the component decide, because a busy dialog must not close.
        event.preventDefault();
        dotNet.invokeMethodAsync("NotifyCancel");
    };
    const onClick = (event) => {
        // Only the backdrop (and padding) targets the dialog element itself.
        if (event.target === dialog) {
            dotNet.invokeMethodAsync("NotifyBackdrop");
        }
    };
    const onKeyDown = (event) => {
        // Some browsers skip the cancel event for a close request, so Escape is handled here too;
        // preventing the default stops the native cancel from raising a second request.
        if (event.key === "Escape" && !event.isComposing) {
            event.preventDefault();
            // A dialog opened from inside another dialog must not also close its parent.
            event.stopPropagation();
            dotNet.invokeMethodAsync("NotifyCancel");
        }
    };

    dialog.addEventListener("cancel", onCancel);
    dialog.addEventListener("click", onClick);
    dialog.addEventListener("keydown", onKeyDown);
    if (!dialog.open) {
        dialog.showModal();
    }

    active.set(id, { dialog, opener, onCancel, onClick, onKeyDown });
    const initial = dialog.querySelector("[autofocus]");
    if (initial) {
        initial.focus();
    }
}

export function release(id) {
    const state = active.get(id);
    if (!state) {
        return;
    }

    active.delete(id);
    state.dialog.removeEventListener("cancel", state.onCancel);
    state.dialog.removeEventListener("click", state.onClick);
    state.dialog.removeEventListener("keydown", state.onKeyDown);
    if (state.dialog.open) {
        state.dialog.close();
    }

    if (state.opener && state.opener.isConnected && typeof state.opener.focus === "function") {
        state.opener.focus();
    }
}
