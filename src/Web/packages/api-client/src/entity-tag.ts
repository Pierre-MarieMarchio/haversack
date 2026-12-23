/**
 * The tag of a response, to send back in `If-Match`, in its strong form: nginx weakens the one of a response it
 * compresses, and `If-Match` refuses a weak tag.
 */
export function entityTag(response: Response): string | undefined {
  return response.headers.get('ETag')?.replace(/^W\//, '');
}
