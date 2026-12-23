import { pageLinks, pageOfAddress, pageParams } from './page.rules';

describe('pageOfAddress', () => {
  it.each([
    [null, 1],
    ['', 1],
    ['abc', 1],
    ['2.5', 1],
    ['0', 1],
    ['-2', 1],
    ['1', 1],
    ['2', 2],
    ['99', 99],
  ])('reads %o as the page %i', (value, page) => {
    expect(pageOfAddress(value)).toBe(page);
  });

  it.each(['10001', '99999999999', '1e30'])('reads %o, too far for the API to take, as a page it takes', (value) => {
    expect(pageOfAddress(value)).toBe(10_000);
  });
});

describe('pageParams', () => {
  it('leaves the first page out of the address, and names any other', () => {
    expect([pageParams(1), pageParams(2)]).toEqual([{ page: null }, { page: 2 }]);
  });
});

describe('pageLinks', () => {
  it.each([
    [1, 1, [1]],
    [1, 2, [1, 2]],
    [2, 2, [1, 2]],
    [1, 7, [1, 2, 'gap', 7]],
    [3, 7, [1, 2, 3, 4, 'gap', 7]],
    [4, 7, [1, 2, 3, 4, 5, 6, 7]],
    [5, 7, [1, 'gap', 4, 5, 6, 7]],
    [7, 7, [1, 'gap', 6, 7]],
    [1, 100, [1, 2, 'gap', 100]],
    [4, 100, [1, 2, 3, 4, 5, 'gap', 100]],
    [50, 100, [1, 'gap', 49, 50, 51, 'gap', 100]],
    [97, 100, [1, 'gap', 96, 97, 98, 99, 100]],
    [100, 100, [1, 'gap', 99, 100]],
  ])('on page %i of %i shows the first, the last, the current one and its neighbours', (page, totalPages, links) => {
    expect(pageLinks(page, totalPages)).toEqual(links);
  });
});
