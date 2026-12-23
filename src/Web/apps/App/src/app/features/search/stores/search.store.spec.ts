import { TestBed } from '@angular/core/testing';
import { SEARCH_PORT, type SearchOutcome, type SearchPort } from '../ports/search.port';
import { SearchStore } from './search.store';

const aria = { id: 'aria', title: 'Aria', lastChangedAt: '2026-12-22T10:00:00Z' };
const brom = { id: 'brom', title: 'Brom', lastChangedAt: '2026-12-20T10:00:00Z' };

function found(...results: (typeof aria)[]): SearchOutcome {
  return { status: 'found', results, totalCount: results.length };
}

describe('SearchStore', () => {
  const searchTitles = vi.fn<SearchPort['searchTitles']>();
  let store: InstanceType<typeof SearchStore>;

  const titles = () => store.entities().map(({ title }) => title);
  const search = (text: string) => store.search('brumes', text);

  function heldAnswer(): (outcome: SearchOutcome) => void {
    let answer: (outcome: SearchOutcome) => void = () => undefined;
    searchTitles.mockReturnValueOnce(new Promise((resolve) => (answer = resolve)));
    return (outcome) => {
      answer(outcome);
    };
  }

  beforeEach(() => {
    searchTitles.mockReset().mockResolvedValue(found(aria));
    TestBed.configureTestingModule({ providers: [SearchStore, { provide: SEARCH_PORT, useValue: { searchTitles } }] });
    store = TestBed.inject(SearchStore);
  });

  it('is closed until something is asked', () => {
    expect(store.isOpen()).toBe(false);
  });

  it('opens while it searches the titles of the space', () => {
    heldAnswer();

    void search('ar');

    expect(searchTitles).toHaveBeenCalledExactlyOnceWith('brumes', 'ar');
    expect([store.isOpen(), store.isSearching(), store.shown()]).toEqual([true, true, 'nothing']);
  });

  it('shows the results in the order given, with their total', async () => {
    searchTitles.mockResolvedValueOnce({ status: 'found', results: [brom, aria], totalCount: 23 });

    await search('r');

    expect([store.shown(), store.shownText(), store.totalCount(), store.isSearching()]).toEqual(['found', 'r', 23, false]);
    expect(titles()).toEqual(['Brom', 'Aria']);
  });

  it.each(['nothingToSearch', 'failed'] as const)('shows no result once the answer is %s', async (status) => {
    await search('ar');
    searchTitles.mockResolvedValueOnce({ status });

    await search('¨');

    expect([store.shown(), store.shownText(), titles()]).toEqual([status, '¨', []]);
  });

  it('keeps what is shown until the next answer', async () => {
    await search('ar');
    heldAnswer();

    void search('br');

    expect([store.shown(), store.shownText(), titles(), store.isSearching()]).toEqual(['found', 'ar', ['Aria'], true]);
  });

  it('keeps no failure while it searches again', async () => {
    searchTitles.mockResolvedValueOnce({ status: 'failed' });
    await search('ar');
    heldAnswer();

    void search('br');

    expect(store.shown()).toBe('nothing');
  });

  it('ignores an earlier answer that comes after a later one', async () => {
    const [earlier, later] = [heldAnswer(), heldAnswer()];
    const sent = [search('ar'), search('br')];

    later(found(brom));
    await sent[1];
    earlier(found(aria));
    await sent[0];

    expect([titles(), store.isSearching()]).toEqual([['Brom'], false]);
  });

  it('goes on waiting for the later answer when an earlier one comes first', async () => {
    const earlier = heldAnswer();
    heldAnswer();
    const sent = search('ar');
    void search('br');

    earlier(found(aria));
    await sent;

    expect([titles(), store.isSearching()]).toEqual([[], true]);
  });

  it('sends nothing for a text already asked', () => {
    heldAnswer();
    void search('ar');

    void search('ar');

    expect(searchTitles).toHaveBeenCalledOnce();
  });

  it('sends nothing for a text already shown', async () => {
    await search('ar');

    await search('ar');

    expect(searchTitles).toHaveBeenCalledOnce();
    expect(titles()).toEqual(['Aria']);
  });

  it('asks again for a text whose search failed', async () => {
    searchTitles.mockResolvedValueOnce({ status: 'failed' });
    await search('ar');

    await search('ar');

    expect(searchTitles).toHaveBeenCalledTimes(2);
    expect(titles()).toEqual(['Aria']);
  });

  it('opens again, without asking, for the text of a closed zone', async () => {
    await search('ar');
    store.close();
    expect(store.isOpen()).toBe(false);

    await search('ar');

    expect(store.isOpen()).toBe(true);
    expect(searchTitles).toHaveBeenCalledOnce();
  });

  it('stays closed when the answer comes after the zone was closed', async () => {
    const answer = heldAnswer();
    const sent = search('ar');
    store.close();

    answer(found(aria));
    await sent;

    expect([store.isOpen(), titles()]).toEqual([false, ['Aria']]);
  });

  it('drops everything once cleared, and a late answer opens nothing again', async () => {
    await search('ar');
    const answer = heldAnswer();
    const sent = search('br');

    store.clear();
    answer(found(brom));
    await sent;

    expect([store.isOpen(), store.isSearching(), store.shown(), titles()]).toEqual([false, false, 'nothing', []]);
  });

  it('asks again for the same text once cleared', async () => {
    await search('ar');
    store.clear();

    await search('ar');

    expect(searchTitles).toHaveBeenCalledTimes(2);
  });

  it('asks again for the search shown, and keeps it until the new answer', async () => {
    await search('ar');
    const answer = heldAnswer();

    const sent = store.refresh('brumes');
    expect([searchTitles.mock.calls.length, store.isSearching(), titles()]).toEqual([2, true, ['Aria']]);
    answer(found(aria, brom));
    await sent;

    expect(searchTitles).toHaveBeenLastCalledWith('brumes', 'ar');
    expect(titles()).toEqual(['Aria', 'Brom']);
  });

  it('drops the answer to a search sent before it asks again', async () => {
    const before = heldAnswer();
    const sent = search('ar');

    await store.refresh('brumes');
    before(found(brom));
    await sent;

    expect(titles()).toEqual(['Aria']);
  });

  it('sends nothing for a closed zone, whose next search of the same text goes out', async () => {
    await search('ar');
    store.close();

    await store.refresh('brumes');
    expect([searchTitles.mock.calls.length, store.isOpen()]).toEqual([1, false]);
    await search('ar');

    expect(searchTitles).toHaveBeenCalledTimes(2);
    expect(store.isOpen()).toBe(true);
  });

  it('asks nothing again while nothing was searched', async () => {
    await store.refresh('brumes');

    expect(searchTitles).not.toHaveBeenCalled();
    expect(store.isOpen()).toBe(false);
  });

  it('counts each search sent, of the same text too, and none that sends nothing', async () => {
    searchTitles.mockResolvedValueOnce({ status: 'failed' });
    await search('ar');
    await search('ar');
    await store.refresh('brumes');
    expect(store.sentCount()).toBe(3);

    await search('ar');

    expect(store.sentCount()).toBe(3);
  });

  it('counts from nothing again once cleared', async () => {
    await search('ar');

    store.clear();

    expect(store.sentCount()).toBe(0);
  });
});
