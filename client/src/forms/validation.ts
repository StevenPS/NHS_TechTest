/** Something@something.something, with no spaces. The API's check is looser, so anything passing this passes there. */
export const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

export const isEmailAddress = (value: string) => EMAIL_PATTERN.test(value)
