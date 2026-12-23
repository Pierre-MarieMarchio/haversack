import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import type { ContentBlock, ContentNode } from '../../models/document.model';

// An unknown block or node may hold anything where a list of nodes is expected.
function nodesOf(content: unknown): readonly ContentNode[] {
  return [content].flat().filter((node): node is ContentNode => typeof node === 'object' && node !== null);
}

/** A document as it reads, without the editor: every text shows, that of a node this App does not know too. */
@Component({
  imports: [NgTemplateOutlet],
  selector: 'app-document-reader',
  templateUrl: './document-reader.html',
  host: { class: 'written-text' },
})
export class DocumentReader {
  readonly blocks = input.required<readonly ContentBlock[]>();

  protected readonly nodes = computed(() => this.blocks().flatMap((block) => nodesOf(block.content)));

  protected kindOf(node: ContentNode): string {
    if (node.type !== 'heading') {
      return node.type;
    }

    const level = node.attrs?.['level'];

    return level === 1 || level === 2 ? `title${String(level)}` : 'unknown';
  }

  protected childrenOf(node: ContentNode): readonly ContentNode[] {
    return nodesOf(node.content);
  }

  protected hasMark(node: ContentNode, type: string): boolean {
    return nodesOf(node.marks).some((mark) => mark.type === type);
  }
}
