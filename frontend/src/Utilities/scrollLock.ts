// Allow iOS devices to disable scrolling of the body/virtual table
// when a modal is open. This will prevent focusing an input in a
// modal causing the modal to close due to scrolling.

let scrollLock = false;
const unlockListeners = new Set<() => void>();

export function isLocked() {
  return scrollLock;
}

export function setScrollLock(locked: boolean) {
  scrollLock = locked;

  if (!locked) {
    unlockListeners.forEach((listener) => listener());
  }
}

export function onScrollUnlock(listener: () => void) {
  unlockListeners.add(listener);

  return () => {
    unlockListeners.delete(listener);
  };
}
