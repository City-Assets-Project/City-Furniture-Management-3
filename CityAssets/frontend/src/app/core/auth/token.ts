/** The JWT lives in sessionStorage, so closing the tab signs the user out. */
const KEY = 'cityassets.token';
export const readToken = (): string | null => sessionStorage.getItem(KEY);
export const writeToken = (value: string): void => sessionStorage.setItem(KEY, value);
export const clearToken = (): void => { sessionStorage.removeItem(KEY); localStorage.removeItem(KEY); };
