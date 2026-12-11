import React, { useCallback, useMemo, useState } from 'react';
import { SelectProvider, useSelect } from 'App/Select/SelectContext';
import TextInput from 'Components/Form/TextInput';
import Button from 'Components/Link/Button';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import Scroller from 'Components/Scroller/Scroller';
import Table from 'Components/Table/Table';
import TableBody from 'Components/Table/TableBody';
import { kinds, scrollDirections } from 'Helpers/Props';
import { SortDirection } from 'Helpers/Props/sortDirections';
import { useSingleSeries } from 'Series/useSeries';
import { CheckInputChanged, InputChanged } from 'typings/inputs';
import clientSideFilterAndSort from 'Utilities/Filter/clientSideFilterAndSort';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import translate from 'Utilities/String/translate';
import getChapterLabel from 'Work/getChapterLabel';
import { getYearVolumeIds } from 'Work/getChildWorks';
import useWorks from 'Work/useWorks';
import Work from 'Work/Work';
import {
  setWorkSelectionSort,
  useWorkSelectionOptions,
} from 'Work/workSelectionOptionsStore';
import SelectWorkRow from './SelectWorkRow';
import styles from './SelectWorkModalContent.module.css';

const columns = [
  {
    name: 'number',
    label: '#',
    isSortable: true,
    isVisible: true,
  },
  {
    name: 'title',
    label: () => translate('Title'),
    isVisible: true,
  },
  {
    name: 'releaseDate',
    label: () => translate('ReleaseDate'),
    isVisible: true,
  },
];

export interface SelectedWork {
  id: number;
  works: Work[];
}

function isMatch(
  item: Work,
  filter: string,
  filterNumber: number,
  seriesTitle?: string
) {
  const label = getChapterLabel(item) || `${item.volumeNumber ?? ''}`;

  return (
    (item.title ?? '').toLowerCase().includes(filter) ||
    (label
      ? label.toLowerCase() === filter
      : (seriesTitle ?? '').toLowerCase().includes(filter)) ||
    item.number === filterNumber
  );
}

interface SelectWorkModalContentProps {
  selectedIds: number[] | string[];
  seriesId?: number;
  volumeNumbers?: number[];
  selectedDetails?: string;
  isSequential: boolean;
  modalTitle: string;
  onWorksSelect(selectedWorks: SelectedWork[]): unknown;
  onModalClose(): unknown;
}

function useSelectableWorks(
  seriesId: number | undefined,
  volumeNumbers: number[] = []
) {
  const isMultiVolume = volumeNumbers.length > 1;

  const result = useWorks({
    seriesId,
    volumeNumber: isMultiVolume ? undefined : volumeNumbers[0],
    isSelection: true,
  });

  const data = useMemo(() => {
    const yearVolumeIds = getYearVolumeIds(result.data);
    const works = result.data.filter(({ id }) => !yearVolumeIds.has(id));

    return isMultiVolume
      ? works.filter((e) => volumeNumbers.includes(e.volumeNumber ?? -1))
      : works;
  }, [result.data, isMultiVolume, volumeNumbers]);

  return { ...result, data };
}

function SelectWorkModalContentInner(props: SelectWorkModalContentProps) {
  const {
    selectedIds,
    seriesId,
    volumeNumbers,
    selectedDetails,
    isSequential,
    modalTitle,
    onWorksSelect,
    onModalClose,
  } = props;

  const [filter, setFilter] = useState('');

  const { isFetching, isFetched, data, error } = useSelectableWorks(
    seriesId,
    volumeNumbers
  );
  const showVolumeNumber = (volumeNumbers?.length ?? 0) !== 1;
  const { chapterTerm, title: seriesTitle } = useSingleSeries(seriesId) ?? {};

  const { sortKey, sortDirection } = useWorkSelectionOptions();

  const {
    allSelected,
    allUnselected,
    selectedCount: selectedWorksCount,
    getSelectedIds,
    selectAll,
    unselectAll,
  } = useSelect<Work>();

  const filterNumber = parseFloat(filter);
  const errorMessage = getErrorMessage(error, translate('WorksLoadError'));
  const selectedCount = selectedIds.length;
  const selectionIsValid =
    selectedWorksCount > 0 && selectedWorksCount % selectedCount === 0;

  const onFilterChange = useCallback(
    ({ value }: InputChanged<string>) => {
      setFilter(value.toLowerCase());
    },
    [setFilter]
  );

  const onSelectAllChange = useCallback(
    ({ value }: CheckInputChanged) => {
      if (value) {
        selectAll();
      } else {
        unselectAll();
      }
    },
    [selectAll, unselectAll]
  );

  const onSortPress = useCallback(
    (newSortKey: string, newSortDirection?: SortDirection) => {
      setWorkSelectionSort({
        sortKey: newSortKey,
        sortDirection: newSortDirection,
      });
    },
    []
  );

  const onWorksSelectWrapper = useCallback(() => {
    const workIds: number[] = getSelectedIds();

    const selectedWorks = data.reduce((acc: Work[], item) => {
      if (workIds.indexOf(item.id) > -1) {
        acc.push(item);
      }

      return acc;
    }, []);

    const worksPerFile = selectedWorks.length / selectedIds.length;
    const sortedWorks = selectedWorks.sort((a, b) => {
      return (a.volumeNumber ?? 0) - (b.volumeNumber ?? 0);
    });

    const mappedWorks = selectedIds.map((id, index): SelectedWork => {
      const startingIndex = index * worksPerFile;
      const works = sortedWorks.slice(
        startingIndex,
        startingIndex + worksPerFile
      );

      return {
        id: id as number,
        works,
      };
    });

    onWorksSelect(mappedWorks);
  }, [selectedIds, data, getSelectedIds, onWorksSelect]);

  let details = selectedDetails;

  if (!details) {
    details =
      selectedCount > 1
        ? translate('CountSelectedFiles', { selectedCount })
        : translate('CountSelectedFile', { selectedCount });
  }

  const items = useMemo(() => {
    const { data: sorted } = clientSideFilterAndSort<Work>(data, {
      sortKey,
      sortDirection,
    });

    return showVolumeNumber
      ? [...sorted].sort(
          (a, b) => (a.volumeNumber ?? 0) - (b.volumeNumber ?? 0)
        )
      : sorted;
  }, [data, sortKey, sortDirection, showVolumeNumber]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>
        {translate('SelectWorksModalTitle', { modalTitle })}
      </ModalHeader>

      <ModalBody
        className={styles.modalBody}
        scrollDirection={scrollDirections.NONE}
      >
        <TextInput
          className={styles.filterInput}
          placeholder={translate('FilterWorksPlaceholder')}
          name="filter"
          value={filter}
          autoFocus={true}
          onChange={onFilterChange}
        />

        <Scroller className={styles.scroller} autoFocus={false}>
          {isFetching ? <LoadingIndicator /> : null}

          {error ? <div>{errorMessage}</div> : null}

          {isFetched && !!items.length ? (
            <Table
              columns={columns}
              selectAll={true}
              allSelected={allSelected}
              allUnselected={allUnselected}
              sortKey={sortKey}
              sortDirection={sortDirection}
              onSortPress={onSortPress}
              onSelectAllChange={onSelectAllChange}
            >
              <TableBody>
                {items.map((item) => {
                  return isMatch(item, filter, filterNumber, seriesTitle) ? (
                    <SelectWorkRow
                      key={item.id}
                      id={item.id}
                      kind={item.kind}
                      volumeNumber={item.volumeNumber}
                      number={item.number}
                      numberLabel={item.numberLabel}
                      absoluteNumber={item.absoluteNumber}
                      title={item.title}
                      releaseDate={item.releaseDate}
                      isSequential={isSequential}
                      showVolumeNumber={showVolumeNumber}
                      chapterTerm={chapterTerm}
                      seriesTitle={seriesTitle}
                    />
                  ) : null;
                })}
              </TableBody>
            </Table>
          ) : null}

          {isFetched && !data.length
            ? translate('NoWorksFoundForSelectedVolume')
            : null}
        </Scroller>
      </ModalBody>

      <ModalFooter className={styles.footer}>
        <div className={styles.details}>{details}</div>

        <div className={styles.buttons}>
          <Button onPress={onModalClose}>{translate('Cancel')}</Button>

          <Button
            kind={kinds.SUCCESS}
            isDisabled={!selectionIsValid}
            onPress={onWorksSelectWrapper}
          >
            {translate('SelectWorks')}
          </Button>
        </div>
      </ModalFooter>
    </ModalContent>
  );
}

function SelectWorkModalContent(props: SelectWorkModalContentProps) {
  const { data } = useSelectableWorks(props.seriesId, props.volumeNumbers);

  return (
    <SelectProvider items={data}>
      <SelectWorkModalContentInner {...props} />
    </SelectProvider>
  );
}

export default SelectWorkModalContent;
