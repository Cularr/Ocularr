import React, { useCallback, useMemo } from 'react';
import FormInput from 'Components/Form/FormInput';
import FormInputHelpText from 'Components/Form/FormInputHelpText';
import FormLabel from 'Components/Form/FormLabel';
import FormRow from 'Components/Form/FormRow';
import { inputTypes, sizes } from 'Helpers/Props';
import { Collection } from 'Series/Series';
import { InputChanged } from 'typings/inputs';
import translate from 'Utilities/String/translate';
import getEditionOptions from './getEditionOptions';

interface EditSeriesAlsoMonitorProps {
  collections: Collection[];
  selectedCollectionId?: number;
  chapterTerm?: string;
  editionsMonitored: Record<number, boolean>;
  onChange: (collectionIds: number[], monitoredIds: number[]) => void;
}

function EditSeriesAlsoMonitor({
  collections,
  selectedCollectionId,
  chapterTerm,
  editionsMonitored,
  onChange,
}: EditSeriesAlsoMonitorProps) {
  const hiddenEditions = useMemo(
    () => collections.filter(({ id }) => id !== selectedCollectionId),
    [collections, selectedCollectionId]
  );

  const values = useMemo(
    () => getEditionOptions(hiddenEditions, chapterTerm),
    [hiddenEditions, chapterTerm]
  );

  const value = hiddenEditions
    .filter(({ id }) => editionsMonitored[id])
    .map(({ id }) => id);

  const handleChange = useCallback(
    ({ value: monitoredIds }: InputChanged<number[]>) => {
      const changedIds = hiddenEditions
        .map(({ id }) => id)
        .filter((id) => monitoredIds.includes(id) !== !!editionsMonitored[id]);

      onChange(changedIds, monitoredIds);
    },
    [hiddenEditions, editionsMonitored, onChange]
  );

  if (!selectedCollectionId || !hiddenEditions.length) {
    return null;
  }

  return (
    <FormRow size={sizes.MEDIUM}>
      <FormLabel>{translate('AlsoMonitor')}</FormLabel>

      <FormInputHelpText text={translate('AlsoMonitorHelpText')} />
      <FormInput
        type={inputTypes.SELECT}
        name="alsoMonitor"
        value={value}
        values={values}
        onChange={handleChange}
      />
    </FormRow>
  );
}

export default EditSeriesAlsoMonitor;
