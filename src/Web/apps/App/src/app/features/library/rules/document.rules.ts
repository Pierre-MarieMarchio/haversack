export function documentAddress(spaceId: string, documentId: string): string[] {
  return ['/spaces', spaceId, 'documents', documentId];
}
